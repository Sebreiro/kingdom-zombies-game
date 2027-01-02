using System;
using System.Collections.Immutable;
using System.Linq;
using System.Text.Json;
using KingdomZombies.Core.Snapshot;
using KingdomZombies.Foundation;
using KingdomZombies.Foundation.Camp;
using KingdomZombies.Foundation.Campaign;
using KingdomZombies.Foundation.Session;
using Shouldly;
using Model = KingdomZombies.Foundation.Camp.FoundationCampInteraction;

namespace KingdomZombies.Verification.Tests;

/// <summary>Builds the worlds, the views and the owner of the keys that the tests of the list of targets use.</summary>
internal static class TargetWorld
{
    internal const string Owner = "survivor-01";
    internal const long Epoch = 5;

    internal static FoundationCampCopy English => _english.Value;

    internal static bool Never()
    {
        throw new InvalidOperationException(message: "nothing may be sent");
    }

    internal static string[] Ids(FoundationRunReadback world)
    {
        return [.. TargetChoice.Find(readback: world, epoch: Epoch, survivor: Owner)
                .Select(selector: target => target.kind + " " + target.id + " " + target.count)];
    }

    internal static string[] Texts(TargetChoice choice)
    {
        return [.. choice.Rows.Select(selector: row => row.Text)];
    }

    /// <summary>Gets the rows of a world as the list shows them.</summary>
    internal static ImmutableArray<TargetRow> Rows(FoundationRunReadback world, RallyView? offer = null)
    {
        return TargetText.Rows(copy: _english.Value, world: world.World, found: TargetChoice.Find(readback: world,
                epoch: Epoch, survivor: Owner), offer: offer ?? Prompt(offer: Offer(price: 25)).Show(now: 0,
                        several: true));
    }

    internal static CampaignViewFrame Frame(string survivor = Owner)
    {
        return new CampaignViewFrame
        {
            Connected = true,
            Survivor = survivor,
            Generation = Epoch,
            World = new CampaignWorld { Exists = true },
        };
    }

    /// <summary>Puts the keys before the given panels, with the same steps as the panel of the list.</summary>
    internal static CampaignWorkspace Workspace(IInputWorkspace panels, FoundationRunReadback world, Func<bool> send,
            Func<FoundationRunReadback>? newest = null)
    {
        var workspace = new CampaignWorkspace(panels: panels, interrupt: () => { });
        workspace.Observe(frame: Frame());
        workspace.Choice.Observe(frame: Frame(), rows: []);
        workspace.Interact = () =>
        {
            if (!workspace.Choice.Open)
            {
                return workspace.Choice.Press(found: TargetChoice.Find(readback: world, epoch: Epoch,
                        survivor: Owner), rows: () => Rows(world: world), send: send);
            }

            _ = workspace.Choice.Take(find: () => TargetChoice.Find(readback: newest?.Invoke() ?? world,
                    epoch: Epoch, survivor: Owner), copy: _english.Value, send: send, use: workspace.Use);
            return true;
        };
        return workspace;
    }

    internal static Model Camp(FoundationRunReadback world)
    {
        var model = new Model();
        _ = model.Observe(signal: Model.Read(readback: world, epoch: Epoch, survivor: Owner), epoch: Epoch,
                connected: true);
        _ = model.SiteState.ObserveSites(sites: FoundationCampSites.InReach(readback: world, epoch: Epoch,
                survivor: Owner), cleared: false, epoch: Epoch, connected: true);
        return model;
    }

    internal static RallyPrompt Prompt(RallyOfferView offer, long now = 0)
    {
        var prompt = new RallyPrompt(copy: _english.Value);
        prompt.Observe(offer: offer, control: Epoch, now: now);
        return prompt;
    }

    internal static RallyOfferView Offer(int price, long money = 25)
    {
        return new RallyOfferView
        {
            Row = new RallyRow
            {
                Id = "left.rally",
                Side = "Left",
                X = -9000,
                Stationed = 8,
                Ready = 8,
                Needed = 8,
                Melee = 4,
                Archers = 4,
                Next = "left.portal.1",
                State = "None",
            },
            Price = price,
            Send = money < price ? "InsufficientMoney" : "Accepted",
            Recall = "SquadReturning",
            Money = money,
        };
    }

    internal static FoundationRunReadback Beside(long actor = -9500)
    {
        return Build(actor: actor, rally: -9000, sites: [("left.tower.1", -10_000)]);
    }

    /// <summary>
    /// Builds a world with the own survivor, with a rally and towers in reach, and with the private views that say so.
    /// The nearby view has the rows of one page and the number of all pages.
    /// </summary>
    internal static FoundationRunReadback Build(long actor = -9500, bool main = false, long? rally = null,
            (string id, long x)[]? sites = null, (string kind, string id)[]? nearby = null, int? total = null,
            int page = 1, bool reversed = false)
    {
        object[] rallies = [new { Id = "right.rally", X = 90_000 }, .. rally is { } x
                ? new object[] { new { Id = "left.rally", X = x } } : []];
        object[] places = [.. (sites ?? []).Select(selector: site => Tower(id: site.id, x: site.x))];
        object[] rows =
        [
            .. (sites ?? []).Select(selector: site => new { Kind = "camp-build", TargetId = site.id, Price = 20,
                Status = "Accepted" }),
            .. rally is null ? [] : new object[]
            {
                new { Kind = "camp-assault", TargetId = "left.rally", Price = 25, Status = "Accepted" },
                new { Kind = "camp-recall", TargetId = "left.rally", Price = 0, Status = "SquadReturning" },
            },
        ];
        if (reversed)
        {
            Array.Reverse(array: rallies);
            Array.Reverse(array: places);
            Array.Reverse(array: rows);
        }

        ImmutableDictionary<string, FoundationRunView> views = ImmutableDictionary<string, FoundationRunView>.Empty
                .Add(key: Model.CampScope, value: View(header: new { AtMainBuilding = main }, rows: rows));
        if (nearby is not null)
        {
            var header = new { Count = total ?? nearby.Length, Page = page, SelectedToken = 0 };
            views = views.Add(key: "nearby", value: View(header: header, rows: [.. nearby.Select(
                    selector: row => new { Kind = row.kind, Id = row.id })]));
        }

        return new FoundationRunReadback(roster: _roster.Value, world: JsonSerializer.SerializeToElement(value: new
        {
            Ground = 0L,
            Actors = new[] { new { Id = Owner, X = actor, Y = 0 } },
            Sites = places,
            Rallies = rallies,
        }), views: views, feedback: null);
    }

    internal static FoundationRunView View(object header, object[] rows)
    {
        return new FoundationRunView(revision: 1, epoch: Epoch, token: 0, header: JsonSerializer.SerializeToElement(
                value: header), rows: [.. rows.Select(selector: row => JsonSerializer.SerializeToElement(value: row))]);
    }

    internal static object Tower(string id, long x)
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

    private static readonly Lazy<FoundationSnapshot> _roster = new(valueFactory: () => SurvivorsMeleeTests.Start()
            .ReadRunPublic().ShouldNotBeNull().roster);

    private static readonly Lazy<FoundationCampCopy> _english = new(valueFactory: CampTabTests.English);
}
