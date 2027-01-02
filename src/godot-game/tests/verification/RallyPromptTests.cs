using System;
using System.Collections.Immutable;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;
using KingdomZombies.Core.Camp.Sites;
using KingdomZombies.Core.Session;
using KingdomZombies.Core.Snapshot;
using KingdomZombies.Foundation.Camp;
using KingdomZombies.Foundation.Camp.Cues;
using KingdomZombies.Foundation.Campaign;
using KingdomZombies.Foundation.Inventory;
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
        prompt.Observe(offer: offer, control: Epoch, now: 0);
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
    /// E145: a rally and the sites beside it are all targets, whichever is nearer and whatever the order of the rows. A
    /// site at the same place stands by its ID. The main building comes first.
    /// </summary>
    [Fact]
    public void Phase08_E145_RallyAndSiteAtTheSameDistance_BothInFixedOrder()
    {
        foreach (bool reversed in new[] { false, true })
        {
            string[] all = ["Rally left.rally", "Site z.tower", "Site left.tower.1"];
            Found(readback: Near(rally: -9000, site: -10_000, actor: -9500, reversed: reversed))
                    .ShouldBe(expected: all);
            Found(readback: Near(rally: -9000, site: -10_000, actor: -9501, reversed: reversed))
                    .ShouldBe(expected: all);
            Found(readback: Near(rally: -9000, site: -10_000, actor: -9499, reversed: reversed))
                    .ShouldBe(expected: all);
            string[] renamed = ["Rally left.rally", "Site z.tower", "Site a.tower"];
            Found(readback: Near(rally: -9000, site: -10_000, actor: -9500, reversed: reversed, tower: "a.tower"))
                    .ShouldBe(expected: renamed);
            Found(readback: Near(rally: -9000, site: -10_000, actor: -9499, reversed: reversed, tower: "a.tower"))
                    .ShouldBe(expected: renamed);
            Found(readback: Near(rally: -9000, site: -10_000, actor: -9000, reversed: reversed, main: true))
                    .ShouldBe(expected: ["Camp main", .. all]);
        }
    }

    /// <summary>
    /// E146: without a rally in reach, a scope, a survivor or a readable row the rally is no target. The sites stay
    /// when only the rally is missing.
    /// </summary>
    [Fact]
    public void Phase08_E146_NothingInReach_GivesNoRally()
    {
        FoundationRunReadback near = Near(rally: -9000, site: -10_000, actor: -9000);
        InReach(readback: near).ShouldBe(expected: "left.rally");
        foreach ((FoundationRunReadback? readback, long epoch, string? survivor, string cause) in new[]
        {
            (null, Epoch, Owner, "no readback"),
            (near, Epoch + 1, Owner, "another control"),
            (near, 0, null, "spectator"),
            (near, Epoch, null, "nobody"),
            (new FoundationRunReadback(roster: near.Roster, world: near.World,
                    views: near.Views.Remove(key: Model.CampScope), feedback: null), Epoch, (string?)Owner, "no scope"),
        })
        {
            RallyReach.InReach(readback: readback, epoch: epoch, survivor: survivor).ShouldBeNull(customMessage: cause);
            TargetChoice.Find(readback: readback, epoch: epoch, survivor: survivor).ShouldBeEmpty(customMessage: cause);
        }

        RallyReach.InReach(readback: near, epoch: Epoch, survivor: "survivor-99").ShouldBeNull(customMessage: "gone");
        string[] sites = ["Site z.tower", "Site left.tower.1"];
        FoundationRunReadback hidden = Near(rally: null, site: -10_000, actor: -9000);
        InReach(readback: hidden).ShouldBeNull(customMessage: "no public row");
        Found(readback: hidden).ShouldBe(expected: sites);
        FoundationRunReadback away = Near(rally: -9000, site: -10_000, actor: -9000, offered: false);
        InReach(readback: away).ShouldBeNull(customMessage: "out of reach");
        Found(readback: away).ShouldBe(expected: sites);
        foreach (string rows in new[] { """[{"Id":"left.rally","X":"x"}]""", """[{"X":1}]""", "3" })
        {
            FoundationRunReadback malformed = Changed(readback: near, change: world => world["Rallies"] =
                    JsonNode.Parse(json: rows));
            InReach(readback: malformed).ShouldBeNull(customMessage: rows);
            Found(readback: malformed).ShouldBe(expected: sites, customMessage: rows);
        }
    }

    /// <summary>
    /// A rally and a site are both counted, also when the site is nearer. The hint shows the number and neither gets
    /// the key alone. A site alone has both, and an open site panel stays as it is.
    /// </summary>
    [Fact]
    public void Signal_RallyAndSite_AreBothCounted()
    {
        foreach (long actor in new[] { -9000, -9900 })
        {
            Model both = Camp(readback: OneTower(readback: Near(rally: -9000, site: -10_000, actor: actor)));
            both.Current.ShouldNotBeNull().Targets.ShouldBe(expected: 2);
            both.Sites.ShouldBe(expected: ["left.tower.1"]);
            both.ReachId.ShouldBe(expected: Model.CountHintCopy);
            TargetText.Hint(copy: _english.Value, count: 2).ShouldBe(expected: "2 things in reach (E).");
            both.DecideSite(command: Command.Interact, workspaceOpen: false)
                    .ShouldBe(expected: CampWindowSiteRoute.None);
        }

        Model site = Camp(readback: OneTower(readback: Near(rally: -9000, site: -10_000, actor: -9900,
                offered: false)));
        site.Current.ShouldNotBeNull().Targets.ShouldBe(expected: 1);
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
            prompt.Observe(offer: offer, control: Epoch, now: 0);
            (prompt.Press(now: 0) is not null).ShouldBe(expected: sends, customMessage: name);
        }

        View(offer: Side()).Title.ShouldBe(expected: "Rally point (left)");
        View(offer: Side() with { Row = Side().Row with { Side = "Right" } }).Title
                .ShouldBe(expected: "Rally point (right)");
        (View(offer: Side()).Portal, View(offer: Away()).Portal, View(offer: Back(count: 5)).Portal).ShouldBe(expected:
                ("Next: Portal 1 (left)", "Target: Portal 1 (left)", null));
    }

    /// <summary>
    /// While a squad comes back the side sends nobody, so its next portal and its next squad do not show, also when
    /// nobody is on the way any more. They are there again as soon as the side is free.
    /// </summary>
    [Fact]
    public void Returning_NextSquad_IsHidden()
    {
        foreach (int count in new[] { 8, 1, 0 })
        {
            RallyView view = View(offer: Back(count: count));
            (view.Portal, view.Squad).ShouldBe(expected: (null, null));
            view.Counts.ShouldStartWith(expected: "Stationed ");
        }

        (View(offer: Side()).Portal, View(offer: Side()).Squad).ShouldBe(expected:
                ("Next: Portal 1 (left)", "Squad: 4 melee · 4 archers"));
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
        View(offer: Mix(melee: 7, archers: 1, unarmed: 0)).Squad.ShouldBe(expected: "Squad: 7 melee · 1 archer");
        View(offer: Mix(melee: 1, archers: 1, unarmed: 1)).Squad.ShouldBe(
                expected: "Squad: 1 melee · 1 archer · 1 unarmed");
    }

    /// <summary>
    /// Counts of zero and one have their forms. When the last member that is away gets a player, the order has nobody
    /// on the way for one moment. Then the line has no number.
    /// </summary>
    [Fact]
    public void Counts_ZeroAndOne_UseTheirForms()
    {
        View(offer: Side(ready: 0)).Counts.ShouldBe(expected: "Stationed 8 · Ready 0");
        RallyOfferView one = Away() with { Row = Away().Row with { Out = 1, Stationed = 0, Ready = 1 } };
        (View(offer: Away()).Squad, View(offer: one).Squad, View(offer: one).Counts).ShouldBe(expected:
                ("Squad out: 8 warriors", "Squad out: 1 warrior", "Stationed 0 · Ready 1"));
        View(offer: Back(count: 1)).Action.ShouldBe(expected: "Returning · 1 warrior on the way");
        View(offer: Back(count: 0)).Action.ShouldBe(expected: "The last squad is still returning.");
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
            prompt.Observe(offer: offer, control: Epoch, now: 0);
            prompt.Press(now: 0).ShouldBeNull(customMessage: name);
        }
    }

    /// <summary>
    /// The command carries exactly what the line shows: rally, price and target, or rally and order. A later world
    /// does not change a command that was already taken.
    /// </summary>
    [Fact]
    public void Press_ShownTerms_AreSentUnchanged()
    {
        RallyPrompt prompt = Prompt();
        prompt.Observe(offer: Side(), control: Epoch, now: 0);
        CampWindowTerms send = prompt.Press(now: 0).ShouldNotBeNull();
        prompt.Observe(offer: Side(next: "left.portal.2") with { Price = 30, Money = 30 }, control: Epoch, now: 1);
        (send.Kind, send.Request.GetRawText()).ShouldBe(expected:
                ("camp-assault", """{"Rally":"left.rally","Price":25,"Target":"left.portal.1"}"""));
        prompt.Press(now: 1).ShouldNotBeNull(customMessage: "a new price or target needs no wait").Request.GetRawText()
                .ShouldBe(expected: """{"Rally":"left.rally","Price":30,"Target":"left.portal.2"}""");

        prompt = Prompt();
        prompt.Observe(offer: Away(order: "assault.left.7"), control: Epoch, now: 0);
        CampWindowTerms recall = prompt.Press(now: 0).ShouldNotBeNull();
        (recall.Kind, recall.Request.GetRawText()).ShouldBe(expected:
                ("camp-recall", """{"Rally":"left.rally","Order":"assault.left.7"}"""));
    }

    /// <summary>
    /// After a change of the offer the line shows no key and no reason for exactly one second. It is the same for each
    /// change of the state or the order, and when the player steps away and back within that time.
    /// </summary>
    [Fact]
    public void OfferChange_SendToRecall_WaitsOneSecond()
    {
        (string name, RallyOfferView before, RallyOfferView after, string waits, string kind)[] changes =
        [
            ("sent", Side(), Away(), "Recall squad · free", "camp-recall"),
            ("came back", Away(), Side(), "Send squad · 25 money", "camp-assault"),
            ("arrived", Back(count: 1), Side(), "Send squad · 25 money", "camp-assault"),
            ("next order", Away(), Away(order: "assault.left.2"), "Recall squad · free", "camp-recall"),
        ];
        foreach ((string name, RallyOfferView before, RallyOfferView after, string waits, string kind) in changes)
        {
            foreach (bool left in new[] { false, true })
            {
                RallyPrompt prompt = Prompt();
                prompt.Observe(offer: before, control: Epoch, now: 5000);
                if (left)
                {
                    prompt.Observe(offer: null, control: Epoch, now: 5500);
                }

                prompt.Observe(offer: after, control: Epoch, now: 5900);
                foreach (long now in new[] { 5900L, 6899L })
                {
                    prompt.Observe(offer: after, control: Epoch, now: now);
                    RallyView view = prompt.Show(now: now).ShouldNotBeNull();
                    (view.Action, view.Reason, view.CanPress).ShouldBe(expected: (waits, null, false),
                            customMessage: name);
                    prompt.Press(now: now).ShouldBeNull(customMessage: name);
                }

                prompt.Observe(offer: after, control: Epoch, now: 6900);
                prompt.Show(now: 6900).ShouldNotBeNull().Action.ShouldBe(expected: "E: " + waits, customMessage: name);
                prompt.Press(now: 6900).ShouldNotBeNull(customMessage: name).Kind.ShouldBe(expected: kind);
            }
        }

        RallyPrompt blocked = Prompt();
        blocked.Observe(offer: Away(), control: Epoch, now: 0);
        RallyOfferView poor = Side(money: 0, send: "InsufficientMoney");
        blocked.Observe(offer: poor, control: Epoch, now: 10);
        blocked.Show(now: 1009).ShouldNotBeNull().Reason.ShouldBeNull();
        blocked.Show(now: 1010).ShouldNotBeNull().ReasonId.ShouldBe(expected: "camp.money.need");
    }

    /// <summary>
    /// The second after a change runs only while the prompt is on the screen. Behind the map or a panel, and away from
    /// the rally, it stands still, so the first E after closing the map cannot recall a squad that another player has
    /// paid for in the meantime.
    /// </summary>
    [Fact]
    public void OfferChange_BehindTheMap_WaitsUntilThePromptWasSeen()
    {
        RallyPrompt prompt = Prompt();
        prompt.Observe(offer: Side(), control: Epoch, now: 0);
        for (long now = 100; now <= 8000; now += 100)
        {
            prompt.Observe(offer: now < 3000 ? Side() : Away(), control: Epoch, now: now, shown: false);
        }

        foreach (long now in new[] { 8016L, 8500L, 9015L })
        {
            prompt.Observe(offer: Away(), control: Epoch, now: now);
            prompt.Press(now: now).ShouldBeNull(customMessage: "seen for " + (now - 8016));
        }

        prompt.Observe(offer: Away(), control: Epoch, now: 9016);
        prompt.Press(now: 9016).ShouldNotBeNull().Kind.ShouldBe(expected: "camp-recall");

        prompt = Prompt();
        prompt.Observe(offer: Side(), control: Epoch, now: 0);
        prompt.Observe(offer: Away(), control: Epoch, now: 100);
        prompt.Observe(offer: Away(), control: Epoch, now: 500, shown: false);
        prompt.Observe(offer: null, control: Epoch, now: 700);
        prompt.Observe(offer: Away(), control: Epoch, now: 1400);
        prompt.Press(now: 1999).ShouldBeNull(customMessage: "400 ms were seen before");
        prompt.Press(now: 2000).ShouldNotBeNull();
    }

    /// <summary>A rally that comes into reach can be used at once, and so can the other rally.</summary>
    [Fact]
    public void OfferChange_FirstSight_NeedsNoWait()
    {
        RallyPrompt prompt = Prompt();
        prompt.Observe(offer: null, control: Epoch, now: 0);
        prompt.Observe(offer: Away(), control: Epoch, now: 1);
        prompt.Press(now: 1).ShouldNotBeNull().Kind.ShouldBe(expected: "camp-recall");
        prompt.Observe(offer: Right(), control: Epoch, now: 2);
        prompt.Press(now: 2).ShouldNotBeNull().Request.GetProperty(propertyName: "Rally").GetString()
                .ShouldBe(expected: "right.rally");

        prompt = Prompt();
        prompt.Observe(offer: Side(), control: Epoch, now: 0);
        prompt.Observe(offer: null, control: Epoch, now: 1);
        prompt.Observe(offer: Away(), control: Epoch, now: 1000);
        prompt.Press(now: 1000).ShouldNotBeNull(customMessage: "the player was away for a second");
    }

    /// <summary>
    /// Ten presses while the host has not answered send one command. The line shows the command on its way, and the
    /// other rally offers nothing until then. Without a receipt nothing was sent and the offer stays.
    /// </summary>
    [Fact]
    public void Press_InFlight_SendsNothing()
    {
        RallyPrompt prompt = Prompt();
        prompt.Observe(offer: Side(), control: Epoch, now: 0);
        prompt.Track(terms: prompt.Press(now: 0).ShouldNotBeNull(), receipt: null, now: 0);
        Send(prompt: prompt, now: 0);
        for (int press = 0; press < 10; press++)
        {
            prompt.Observe(offer: Side(), control: Epoch, now: press * 1000L);
            prompt.Resolve(feedback: (Sequence - 1, "Accepted", false), now: press * 1000L);
            prompt.Press(now: press * 1000L).ShouldBeNull();
        }

        RallyView view = prompt.Show(now: 9000).ShouldNotBeNull();
        (view.Action, view.Reason, view.CanPress).ShouldBe(expected: ("Sending squad…", null, false));
        prompt.Observe(offer: Right(), control: Epoch, now: 9001);
        (prompt.Show(now: 9001).ShouldNotBeNull().Action, prompt.Press(now: 9001)).ShouldBe(expected:
                ("Send squad · 25 money", null));
        prompt.Resolve(feedback: (Sequence + 1, "Accepted", false), now: 9002);
        prompt.Press(now: 9002).ShouldNotBeNull(customMessage: "a newer answer replaced the lost one");
    }

    /// <summary>
    /// After an accepted answer the line keeps its text until the first world that shows the result, at most one
    /// second. It holds for a send, for a recall with a way home and for one without, which has no message.
    /// </summary>
    [Fact]
    public void Pending_AcceptedAnswer_StaysUntilTheWorldShowsIt()
    {
        (RallyOfferView before, RallyOfferView after, string pending, string? message, string line)[] commands =
        [
            (Side(), Away(), "Sending squad…", "Squad sent to Portal 1 (left).", "Recall squad · free"),
            (Away(), Back(count: 8), "Recalling squad…", "Squad recalled. 8 warriors are returning.",
                "Returning · 8 warriors on the way"),
            (Away(), Side(), "Recalling squad…", null, "Send squad · 25 money"),
        ];
        foreach ((RallyOfferView before, RallyOfferView after, string pending, string? message, string line)
                in commands)
        {
            RallyPrompt prompt = Prompt();
            prompt.Observe(offer: before, control: Epoch, now: 0);
            Send(prompt: prompt, now: 0);
            prompt.Resolve(feedback: (Sequence, "Accepted", false), now: 100);
            prompt.Observe(offer: before, control: Epoch, now: 1099);
            (prompt.Show(now: 1099).ShouldNotBeNull().Action, prompt.Press(now: 1099)).ShouldBe(expected:
                    (pending, null));
            prompt.Observe(offer: after, control: Epoch, now: 1099);
            RallyView view = prompt.Show(now: 1099).ShouldNotBeNull();
            (view.Message, view.Refused, view.Action).ShouldBe(expected: (message, false, line));

            RallyPrompt late = Prompt();
            late.Observe(offer: before, control: Epoch, now: 0);
            Send(prompt: late, now: 0);
            late.Resolve(feedback: (Sequence, "Accepted", false), now: 100);
            late.Observe(offer: before, control: Epoch, now: 1100);
            late.Press(now: 1100).ShouldNotBeNull(customMessage: "the wait for the world ends");
        }
    }

    /// <summary>
    /// A message tells what the squad does, so it goes as soon as a newer world says something else: another player
    /// calls the sent squad back, the sent squad is gone, or the recalled one is home. Another world with the same
    /// state changes nothing. It is the same when the first world after the answer comes late: the message already
    /// shows then, and it goes unless this world agrees with it.
    /// </summary>
    [Fact]
    public void Message_SideDoesSomethingElse_GoesAtOnce()
    {
        (string name, RallyOfferView[] worlds, string? message)[] cases =
        [
            ("sent, still out", [Side(), Away(), Away()], "campaign.rally.sent"),
            ("sent, called back", [Side(), Away(), Back(count: 8)], null),
            ("sent, called back between two worlds", [Side(), Back(count: 8)], null),
            ("sent, nobody left", [Side(), Away(), Side()], null),
            ("recalled, one is home", [Away(), Back(count: 8), Back(count: 7)], "campaign.rally.recalled"),
            ("recalled, all are home", [Away(), Back(count: 8), Side()], null),
            ("recalled, the next one is out", [Away(), Back(count: 1), Away(order: "assault.left.2")], null),
            ("sent, the next one is out", [Side(), Away(), Away(order: "assault.left.2")], null),
        ];
        foreach ((string name, RallyOfferView[] worlds, string? message) in cases)
        {
            RallyPrompt prompt = Prompt();
            prompt.Observe(offer: worlds[0], control: Epoch, now: 0);
            Send(prompt: prompt, now: 0, status: "Accepted");
            for (int index = 1; index < worlds.Length; index++)
            {
                prompt.Observe(offer: worlds[index], control: Epoch, now: index * 10);
            }

            prompt.Show(now: worlds.Length * 10).ShouldNotBeNull().MessageId.ShouldBe(expected: message,
                    customMessage: name);
        }

        const string Sent = "campaign.rally.sent";
        const string Recalled = "campaign.rally.recalled";
        (string name, RallyOfferView before, RallyOfferView[] worlds, string told, string? message)[] late =
        [
            ("sent, late and out", Side(), [Away()], Sent, Sent),
            ("sent, late and called back", Side(), [Back(count: 8)], Sent, null),
            ("sent, late and out, then home", Side(), [Away(), Side()], Sent, null),
            ("recalled, late and still out", Away(), [Away()], Recalled, Recalled),
            ("recalled, late and on the way", Away(), [Back(count: 8)], Recalled, Recalled),
            ("recalled, late and all are home", Away(), [Side()], Recalled, null),
            ("recalled, late and the next one is out", Away(), [Away(order: "assault.left.2")], Recalled, null),
            ("recalled, late and on the way, then home", Away(), [Back(count: 8), Side()], Recalled, null),
        ];
        foreach ((string name, RallyOfferView before, RallyOfferView[] worlds, string told, string? message) in late)
        {
            RallyPrompt prompt = Prompt();
            prompt.Observe(offer: before, control: Epoch, now: 0);
            Send(prompt: prompt, now: 0, status: "Accepted");
            prompt.Observe(offer: before, control: Epoch, now: 1000);
            prompt.Show(now: 1000).ShouldNotBeNull().MessageId.ShouldBe(expected: told, customMessage: name);
            for (int index = 0; index < worlds.Length; index++)
            {
                prompt.Observe(offer: worlds[index], control: Epoch, now: 1100 + (index * 10));
            }

            prompt.Show(now: 1200).ShouldNotBeNull().MessageId.ShouldBe(expected: message, customMessage: name);
        }

        RallyPrompt refused = Prompt();
        refused.Observe(offer: Side(), control: Epoch, now: 0);
        Send(prompt: refused, now: 0, status: "SquadOut");
        refused.Observe(offer: Away(), control: Epoch, now: 10);
        refused.Observe(offer: Back(count: 2), control: Epoch, now: 20);
        refused.Show(now: 20).ShouldNotBeNull().MessageId.ShouldBe(expected: "campaign.rally.send-failed");
    }

    /// <summary>
    /// A guest whose connection stalls after his command gets the answer and the newest world in one frame. When this
    /// world shows the next squad of another player already, no message about the first one starts. A send names its
    /// portal, so it says nothing wrong about a squad to the same one.
    /// </summary>
    [Fact]
    public void Message_NextSquadWithTheAnswer_NeverStarts()
    {
        const string Next = "assault.left.2";
        RallyOfferView elsewhere = Away(order: Next, target: "left.portal.2");
        (string name, RallyOfferView before, RallyOfferView newest, string? message)[] cases =
        [
            ("recalled, the same one is on the way", Away(), Back(count: 8), "campaign.rally.recalled"),
            ("recalled, the next one is out", Away(), Away(order: Next), null),
            ("recalled, the next one is on the way", Away(), Back(count: 8, order: Next), null),
            ("sent, a squad is out to its portal", Side(), Away(), "campaign.rally.sent"),
            ("sent, the next one is out to another portal", Side(), elsewhere, null),
        ];
        foreach ((string name, RallyOfferView before, RallyOfferView newest, string? message) in cases)
        {
            foreach (bool worldFirst in new[] { true, false })
            {
                RallyPrompt prompt = Prompt();
                prompt.Observe(offer: before, control: Epoch, now: 0);
                Send(prompt: prompt, now: 0);
                prompt.Observe(offer: worldFirst ? newest : before, control: Epoch, now: 1500);
                prompt.Resolve(feedback: (Sequence, "Accepted", false), now: 1500);
                prompt.Observe(offer: newest, control: Epoch, now: 1500);
                prompt.Show(now: 1500).ShouldNotBeNull().MessageId.ShouldBe(expected: message, customMessage: name);
            }
        }

        RallyPrompt late = Prompt();
        late.Observe(offer: Side(), control: Epoch, now: 0);
        Send(prompt: late, now: 0, status: "Accepted");
        late.Observe(offer: Side(), control: Epoch, now: 1000);
        late.Show(now: 1000).ShouldNotBeNull().MessageId.ShouldBe(expected: "campaign.rally.sent");
        late.Observe(offer: elsewhere, control: Epoch, now: 1100);
        late.Show(now: 1100).ShouldNotBeNull().MessageId.ShouldBeNull();
    }

    /// <summary>
    /// A squad that is recalled inside the border is back at once, so no message says that somebody is returning. The
    /// next send waits.
    /// </summary>
    [Fact]
    public void Recall_InsideTheBorder_GoesStraightToSend()
    {
        RallyPrompt prompt = Prompt();
        prompt.Observe(offer: Away(), control: Epoch, now: 0);
        Send(prompt: prompt, now: 0, status: "Accepted");
        prompt.Observe(offer: Side(), control: Epoch, now: 20);
        RallyView view = prompt.Show(now: 20).ShouldNotBeNull();
        (view.Message, view.MessageId, view.Action, view.CanPress).ShouldBe(expected:
                (null, null, "Send squad · 25 money", false));
        prompt.Press(now: 1019).ShouldBeNull();
        prompt.Press(now: 1020).ShouldNotBeNull().Kind.ShouldBe(expected: "camp-assault");
    }

    /// <summary>A refused send tells its reason for six seconds over the current offer.</summary>
    [Fact]
    public void Rejection_Send_ShowsReasonForSixSeconds()
    {
        RallyPrompt prompt = Prompt();
        prompt.Observe(offer: Side(), control: Epoch, now: 0);
        Send(prompt: prompt, now: 0);
        RallyOfferView poor = Side(money: 24, send: "InsufficientMoney");
        prompt.Observe(offer: poor, control: Epoch, now: 100);
        prompt.Resolve(feedback: (Sequence, "InsufficientMoney", false), now: 100);
        RallyView view = prompt.Show(now: 6099).ShouldNotBeNull();
        (view.Message, view.MessageId, view.Refused).ShouldBe(expected: ("Squad not sent: Need 25 carried money; "
                + "you carry 24. No money was spent.", "campaign.rally.send-failed", true));
        (view.Action, view.ReasonId).ShouldBe(expected: ("Send squad · 25 money", "camp.money.need"));
        prompt.Show(now: 6100).ShouldNotBeNull().Message.ShouldBeNull();
    }

    /// <summary>A refused recall costs nothing, so its message says nothing about money.</summary>
    [Fact]
    public void Rejection_Recall_NeverMentionsMoney()
    {
        foreach (string status in new[] { "SquadReturning", "StaleQuote", "OutOfReach", "Unheard" })
        {
            RallyPrompt prompt = Prompt();
            prompt.Observe(offer: Away(), control: Epoch, now: 0);
            Send(prompt: prompt, now: 0, status: status);
            RallyView view = prompt.Show(now: 0).ShouldNotBeNull();
            view.MessageId.ShouldBe(expected: "campaign.rally.recall-failed", customMessage: status);
            view.Message.ShouldNotBeNull().ShouldNotContain(expected: "money");
            view.Message.ShouldNotContain(expected: "..");
        }

        RallyText.Refused(copy: _english.Value, kind: "camp-recall", status: "SquadReturning", offer: Back(count: 1))
                .text.ShouldBe(expected: "Squad not recalled: The squad is already returning.");
    }

    /// <summary>A success shows for two seconds. A new command and the end of the prompt take a message away.</summary>
    [Fact]
    public void Success_Message_ShowsForTwoSeconds()
    {
        RallyPrompt prompt = Prompt();
        prompt.Observe(offer: Side(), control: Epoch, now: 0);
        Send(prompt: prompt, now: 0, status: "Accepted");
        prompt.Observe(offer: Away(), control: Epoch, now: 10);
        prompt.Show(now: 2009).ShouldNotBeNull().MessageId.ShouldBe(expected: "campaign.rally.sent");
        prompt.Show(now: 2010).ShouldNotBeNull().Message.ShouldBeNull();

        Send(prompt: prompt, now: 1500);
        prompt.Show(now: 1500).ShouldNotBeNull().Message.ShouldBeNull(customMessage: "a new command");
        prompt.Resolve(feedback: (Sequence, "OutOfReach", false), now: 1600);
        prompt.Show(now: 1600).ShouldNotBeNull().Message.ShouldNotBeNull();
        prompt.Observe(offer: null, control: Epoch, now: 1700);
        prompt.Observe(offer: Away(), control: Epoch, now: 1710);
        prompt.Show(now: 1710).ShouldNotBeNull().Message.ShouldBeNull(customMessage: "the end of the prompt");
    }

    /// <summary>
    /// The prompt goes at once when the player leaves. Only a refusal of a command on its way still tells its reason,
    /// for two seconds, and a new prompt takes that notice away.
    /// </summary>
    [Fact]
    public void AccessLost_RejectedRequest_ShowsTheNotice()
    {
        const string Refused = "Squad not sent: You are out of reach. No money was spent.";
        RallyPrompt prompt = Prompt();
        prompt.Observe(offer: Side(), control: Epoch, now: 0);
        Send(prompt: prompt, now: 0);
        prompt.Observe(offer: null, control: Epoch, now: 50);
        (prompt.Show(now: 50), prompt.Press(now: 50), prompt.Notice(now: 50)).ShouldBe(expected: (null, null, null));
        prompt.Resolve(feedback: (Sequence, "OutOfReach", false), now: 100);
        prompt.Notice(now: 2099).ShouldBe(expected: Refused);
        prompt.Notice(now: 2100).ShouldBeNull();
        prompt.Observe(offer: Right(), control: Epoch, now: 200);
        (prompt.Notice(now: 200), prompt.Show(now: 200).ShouldNotBeNull().Message).ShouldBe(expected: (null, null));

        foreach (string status in new[] { "Accepted", "" })
        {
            prompt = Prompt();
            prompt.Observe(offer: Side(), control: Epoch, now: 0);
            if (status.Length > 0)
            {
                Send(prompt: prompt, now: 0);
            }

            prompt.Observe(offer: null, control: Epoch, now: 50);
            prompt.Resolve(feedback: (Sequence, status, false), now: 100);
            prompt.Observe(offer: null, control: Epoch, now: 1100);
            prompt.Notice(now: 1100).ShouldBeNull(customMessage: status);
        }
    }

    /// <summary>
    /// Two players press at once and the second is refused. It reads why, while its line already shows the recall of
    /// the other squad without the key.
    /// </summary>
    [Fact]
    public void TwoPlayers_SamePress_SecondReadsTheReason()
    {
        RallyPrompt prompt = Prompt();
        prompt.Observe(offer: Side(), control: Epoch, now: 0);
        Send(prompt: prompt, now: 0);
        prompt.Observe(offer: Away(), control: Epoch, now: 100);
        prompt.Resolve(feedback: (Sequence, "SquadOut", false), now: 100);
        RallyView view = prompt.Show(now: 100).ShouldNotBeNull();
        view.Message.ShouldBe(
                expected: "Squad not sent: A squad is already out on this side. No money was spent.");
        (view.Action, view.CanPress).ShouldBe(expected: ("Recall squad · free", false));
        prompt.Press(now: 1099).ShouldBeNull();
        prompt.Press(now: 1100).ShouldNotBeNull().Kind.ShouldBe(expected: "camp-recall");
    }

    /// <summary>A new control and a reset forget the request, the wait and every message.</summary>
    [Fact]
    public void NewControlOrReset_ForgetsEverything()
    {
        foreach (bool reset in new[] { true, false })
        {
            RallyPrompt prompt = Prompt();
            prompt.Observe(offer: Away(), control: Epoch, now: 0);
            prompt.Observe(offer: Side(), control: Epoch, now: 10);
            prompt.Observe(offer: Side(), control: Epoch, now: 1010);
            Send(prompt: prompt, now: 1010);
            long control = Epoch + 1;
            if (reset)
            {
                prompt.Reset();
                (prompt.Show(now: 1020), prompt.Press(now: 1020)).ShouldBe(expected: (null, null));
                control = Epoch;
            }

            prompt.Observe(offer: Away(), control: control, now: 1020);
            prompt.Resolve(feedback: (Sequence, "NotEnoughReady", false), now: 1020);
            RallyView view = prompt.Show(now: 1020).ShouldNotBeNull();
            (view.Message, view.CanPress, prompt.Notice(now: 1020)).ShouldBe(expected: (null, true, null));
        }
    }

    /// <summary>The usual prompt has the frame of the contract, one line longer with a message.</summary>
    [Fact]
    public void Panel_UsualText_MeetsTheContractFrame()
    {
        RallyLayout usual = Layout(message: 0);
        usual.Panel.ShouldBe(expected: new InventoryModelRect(x: 320, y: 140, width: 640, height: 96));
        (usual.SquadTop, usual.Action).ShouldBe(expected:
                (32, new InventoryModelRect(x: 16, y: 56, width: 608, height: 32)));
        RallyLayout told = Layout(message: 1);
        told.Panel.ShouldBe(expected: new InventoryModelRect(x: 320, y: 140, width: 640, height: 120));
        (told.MessageTop, told.Action.Y).ShouldBe(expected: (56, 80));
    }

    /// <summary>Every more line makes the panel 24 px higher, and its upper edge stays.</summary>
    [Fact]
    public void Panel_MoreLines_GrowsDownward()
    {
        Layout(message: 2).Panel.ShouldBe(expected: new InventoryModelRect(x: 320, y: 140, width: 640, height: 144));
        RallyLayout[] higher =
        [
            Layout(message: 1),
            RallyLayout.Of(title: 2, squad: 1, message: 0, offer: 1, reason: 1, beside: true),
            RallyLayout.Of(title: 1, squad: 2, message: 0, offer: 1, reason: 1, beside: true),
            RallyLayout.Of(title: 1, squad: 1, message: 0, offer: 1, reason: 2, beside: true),
            RallyLayout.Of(title: 1, squad: 1, message: 0, offer: 1, reason: 1, beside: false),
        ];
        foreach (RallyLayout layout in higher)
        {
            (layout.Panel.Height, layout.Panel.Y).ShouldBe(expected: (120, 140));
            (layout.Action.Y + layout.Action.Height).ShouldBe(expected: 112);
        }
    }

    /// <summary>
    /// The panel stays at its row under a hint of the usual place and the rows of four players. It begins 4 px below a
    /// hint that a clock of two lines moved down, a transfer notice, a notice of three lines in the slot at row 76 or a
    /// waiting row of the roster. A notice of one or two lines leaves it alone.
    /// </summary>
    [Fact]
    public void Drop_LowHintNoticeOrRoster_BeginsBelowIt()
    {
        RallyLayout.Drop(hint: null, transfer: null, notice: null, roster: null).ShouldBe(expected: 0);
        RallyLayout.Drop(hint: 133, transfer: null, notice: null, roster: 128).ShouldBe(expected: 0);
        RallyLayout.Drop(hint: 157, transfer: null, notice: null, roster: 128).ShouldBe(expected: 21);
        RallyLayout.Drop(hint: 133, transfer: null, notice: null, roster: 152).ShouldBe(expected: 16);
        RallyLayout.Drop(hint: 133, transfer: 165.2, notice: null, roster: 152).ShouldBe(expected: 30);
        RallyLayout.Drop(hint: 133, transfer: null, notice: 112, roster: 128).ShouldBe(expected: 0);
        RallyLayout.Drop(hint: 133, transfer: null, notice: 136, roster: 128).ShouldBe(expected: 0);
        RallyLayout.Drop(hint: 133, transfer: null, notice: 156.5, roster: 152).ShouldBe(expected: 21);
        RallyLayout.Drop(hint: 133, transfer: 165.2, notice: 199, roster: 152).ShouldBe(expected: 63);
    }

    /// <summary>
    /// The cues of the camp can lie in the place of the prompt, for example the work bar of a high tower beside the
    /// rally. They are drawn over it, and both stay below the panels and the victory card.
    /// </summary>
    [Fact]
    public void Layers_CueInThePlaceOfThePrompt_IsDrawnOverIt()
    {
        InventoryModelRect prompt = RallyLayout.Of(title: 1, squad: 1, message: 0, offer: 1, reason: 0,
                beside: true).Panel;
        CampCueStyle.Box.Intersects(other: prompt).ShouldBeTrue();
        CampCueStyle.Layer.ShouldBeGreaterThan(expected: RallyLayout.PanelLayer);
        CampCueStyle.Layer.ShouldBeLessThan(expected: InventoryLayers.Workspace);
        InventoryLayers.Workspace.ShouldBeLessThan(expected: OutcomeLayout.CardLayer);
    }

    /// <summary>
    /// The victory card hides the prompt like a panel or the map, for the host and for a guest. After Continue it is
    /// free again.
    /// </summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void PromptFree_VictoryCardPanelOrMap_HidesThePrompt(bool hosting)
    {
        var play = new CampaignViewFrame { Hosting = hosting, Lan = true, Survivor = Owner, Generation = Epoch };
        CampaignViewFrame card = play with { World = new CampaignWorld { Exists = true, VictoryShown = true } };
        play.PromptFree.ShouldBeTrue();
        (play with { PanelOpen = true }).PromptFree.ShouldBeFalse();
        (play with { MapOpen = true }).PromptFree.ShouldBeFalse();
        card.PromptFree.ShouldBeFalse();
        (card with { World = card.World with { VictoryShown = false } }).PromptFree.ShouldBeTrue();
    }

    /// <summary>The reason stands 16 px beside the offer while 200 px are left there, and below it with less.</summary>
    [Fact]
    public void Reason_Place_FollowsTheFreeWidth()
    {
        RallyLayout.Reason(offerWidth: 180).ShouldBe(expected: (220, 396, true));
        RallyLayout.Reason(offerWidth: 376).ShouldBe(expected: (416, 200, true));
        RallyLayout.Reason(offerWidth: 376.2).ShouldBe(expected: (24, 592, false));
        RallyLayout.Reason(offerWidth: 700).ShouldBe(expected: (24, 592, false));
    }

    /// <summary>Without a prompt there is no report.</summary>
    [Fact]
    public void Report_WithoutPrompt_IsNull()
    {
        RallyPrompt prompt = Prompt();
        prompt.Report(now: 0).ShouldBeNull();
        prompt.Observe(offer: Side(), control: Epoch, now: 0);
        prompt.Report(now: 0).ShouldNotBeNull();
        prompt.Observe(offer: null, control: Epoch, now: 1);
        prompt.Report(now: 1).ShouldBeNull();
    }

    /// <summary>The report has the numbers of the row and the text IDs of what shows.</summary>
    [Fact]
    public void Report_EachForm_EqualsTheShownValues()
    {
        RallyPrompt prompt = Prompt();
        RallyOfferView poor = Mix(melee: 4, archers: 2, unarmed: 2) with { Money = 24, Send = "InsufficientMoney" };
        prompt.Observe(offer: poor, control: Epoch, now: 0);
        prompt.Report(now: 0).ShouldBe(expected: new RallyReport
        {
            Id = "left.rally",
            Action = "Send",
            State = "None",
            Stationed = 8,
            Ready = 8,
            Needed = 8,
            Melee = 4,
            Archers = 2,
            Unarmed = 2,
            Price = 25,
            Next = "left.portal.1",
            Reason = "camp.money.need",
        });

        prompt = Prompt();
        prompt.Observe(offer: Away(), control: Epoch, now: 0);
        Send(prompt: prompt, now: 0, status: "OutOfReach");
        RallyReport away = prompt.Report(now: 0).ShouldNotBeNull();
        (away.Action, away.State, away.Out, away.Order, away.Target, away.Reason, away.Message).ShouldBe(expected:
                ("Recall", "Out", 8, "assault.left.1", "left.portal.1", null, "campaign.rally.recall-failed"));
        prompt.Observe(offer: Back(count: 5), control: Epoch, now: 10);
        RallyReport back = prompt.Report(now: 6000).ShouldNotBeNull();
        (back.Action, back.State, back.Out, back.OnTheWay, back.Message).ShouldBe(expected:
                ("Send", "Returning", 0, 5, null));
    }

    /// <summary>The cloth has six pictures, eight a second, and depends only on the time of the world.</summary>
    [Fact]
    public void Banner_Frames_LoopWithTheGameTime()
    {
        long[] times = [0, 124, 125, 250, 375, 500, 625, 749, 750, 6_000_125];
        times.Select(selector: time => Flags(elapsed: time, rallies: -9000)[index: 0].Picture).ShouldBe(
                expected: [0, 0, 1, 2, 3, 4, 5, 5, 0, 1]);
        Flags(elapsed: 375, rallies: -9000).ShouldBe(expected: Flags(elapsed: 375, rallies: -9000));
    }

    /// <summary>The banner stands at the published place at once, counted from the origin of the world.</summary>
    [Fact]
    public void Banner_BorderMoves_StandsAtTheNewPlace()
    {
        RallyFlag before = Flags(elapsed: 0, rallies: -9000).ShouldHaveSingleItem();
        RallyFlag after = Flags(elapsed: 0, rallies: -14_000).ShouldHaveSingleItem();
        (before.Id, before.X, after.X).ShouldBe(expected: ("rally.0", -160, -240));
    }

    /// <summary>
    /// Both apple trees beside the walls and every other plant stand behind a banner, and every character stands in
    /// front of it. An archer of a tower shares its layer and has a later node of the world, so it is in front too.
    /// </summary>
    [Fact]
    public void Banner_AmongPlantsAndPeople_StandsBetweenThem()
    {
        CampArtCatalog art = CampWorldCueTests.Packaged();
        foreach (string plant in _plants)
        {
            art.MapNode(id: plant).ShouldNotBeNull(customMessage: plant).Z.ShouldBeLessThan(expected: RallyFlag.Layer,
                    customMessage: plant);
        }

        CampWorldLayer.Ground.ShouldBeGreaterThanOrEqualTo(expected: RallyFlag.Layer);
        Math.Max(val1: CampWorldLayer.Ground, val2: RallyFlag.Layer).ShouldBeLessThan(expected: Characters);
    }

    /// <summary>A rally without a public row has no banner.</summary>
    [Fact]
    public void Banner_NoRow_IsGone()
    {
        Flags(elapsed: 0).ShouldBeEmpty();
        Flags(elapsed: 0, -9000, 9000).Select(selector: flag => flag.Id).ShouldBe(expected: ["rally.0", "rally.1"]);
    }

    private const string Owner = SurvivorsMeleeTests.Owner;
    private const long Epoch = 4;

    /// <summary>The sequence of the command that a test sends.</summary>
    private const long Sequence = 5;

    /// <summary>The layer of zombies and fallen characters. Living survivors stand even further in front.</summary>
    private const int Characters = 5;

    /// <summary>The nodes of the plants in the clearing of the camp, where the first banners stand.</summary>
    private static readonly string[] _plants = ["left.fruit.1.base", "left.fruit.1.stock.0", "left.berry.1.base",
        "left.berry.1.stock.0", "right.fruit.1.base", "right.fruit.1.stock.0", "right.berry.1.base",
        "right.berry.1.stock.0"];

    /// <summary>The roster of a plain run; no rule here reads it.</summary>
    private static readonly Lazy<FoundationSnapshot> _roster = new(valueFactory: () => SurvivorsMeleeTests.Start()
            .ReadRunPublic().ShouldNotBeNull().roster);

    private static readonly Lazy<FoundationCampCopy> _english = new(valueFactory: CampTabTests.English);

    private static RallyPrompt Prompt()
    {
        return new RallyPrompt(copy: _english.Value);
    }

    /// <summary>Presses E once and follows the command with this answer; a guest gets Pending first.</summary>
    private static void Send(RallyPrompt prompt, long now, string status = "Pending")
    {
        prompt.Track(terms: prompt.Press(now: now).ShouldNotBeNull(), receipt: (Sequence, status), now: now);
    }

    /// <summary>Gets the places of a prompt whose other texts have one line.</summary>
    private static RallyLayout Layout(int message)
    {
        return RallyLayout.Of(title: 1, squad: 1, message: message, offer: 1, reason: 1, beside: true);
    }

    /// <summary>Gets the banners of a world whose origin is at 1000.</summary>
    private static ImmutableArray<RallyFlag> Flags(long elapsed, params double[] rallies)
    {
        return RallyFlag.Read(world: new CampaignWorld
        {
            Elapsed = elapsed,
            Origin = 1000,
            Rallies = [.. rallies.Select(selector: (x, index) => new RallyRow { Id = "rally." + index, X = x })],
        });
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
    private static RallyOfferView Away(string order = "assault.left.1", string target = "left.portal.1")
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
                Target = target,
                Out = 8,
            },
        };
    }

    /// <summary>The left side whose squad comes back from the first portal.</summary>
    private static RallyOfferView Back(int count, string order = "assault.left.1")
    {
        RallyOfferView away = Away(order: order);
        return away with
        {
            Send = "SquadReturning",
            Recall = "SquadReturning",
            Row = away.Row with { State = "Returning", Out = 0, OnTheWay = count, Next = "left.portal.2" },
        };
    }

    /// <summary>The right side, ready to send.</summary>
    private static RallyOfferView Right()
    {
        RallyOfferView side = Side(next: "right.portal.1");
        return side with { Row = side.Row with { Id = "right.rally", Side = "Right", X = 9000 } };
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
        CampRecruitTests.Grow(session: session, count: 3, role: session.Definitions.InitialRole);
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
                readback: readback, epoch: epoch, survivor: survivor, rally: RallyReach.InReach(readback: readback,
                        epoch: epoch, survivor: survivor));
    }

    private static string? InReach(FoundationRunReadback readback)
    {
        return RallyReach.InReach(readback: readback, epoch: Epoch, survivor: Owner);
    }

    /// <summary>Gets the exact list of the targets of a readback.</summary>
    private static string[] Found(FoundationRunReadback readback)
    {
        return [.. TargetChoice.Find(readback: readback, epoch: Epoch, survivor: Owner).Select(
                selector: target => target.kind + " " + target.id)];
    }

    /// <summary>Takes the second tower out of the world, so one site is left.</summary>
    private static FoundationRunReadback OneTower(FoundationRunReadback readback)
    {
        return Changed(readback: readback, change: world => world["Sites"] = new JsonArray(items: [.. world["Sites"]
                .ShouldNotBeNull().AsArray().Where(predicate: site => (string?)site?["Id"] is not "z.tower")
                .Select(selector: site => site?.DeepClone())]));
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
