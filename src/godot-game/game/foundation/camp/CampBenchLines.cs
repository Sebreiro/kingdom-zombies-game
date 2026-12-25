using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Globalization;
using System.Linq;
using System.Text.Json;
using Interaction = KingdomZombies.Foundation.Camp.FoundationCampInteraction;
using Reader = KingdomZombies.Foundation.Camp.CampOrderReader;

namespace KingdomZombies.Foundation.Camp;

/// <summary>
/// Words the bench of a standing workshop (specification 17.9, Workshop): what happens now or what the bench waits for,
/// the queue as a strip of slots, one tile for each product, the shelf of the finished products, the answer to the last
/// press, and the exact terms of a press. The number of slots, tiles and cells comes from
/// <see cref="CampBuildingFacts"/>, so nothing on the bench moves when its content changes. Only a full queue and a
/// pending answer turn a product off: the host takes a click with too little wood, without a master, at night and
/// during an alarm, and the state line then says what the bench waits for.
/// </summary>
internal static class CampBenchLines
{
    internal const string CraftName = "Craft_";
    internal const string QueueName = "Queue_";
    internal const string ReadyName = "Ready_";

    /// <summary>Gets every TXT-01 row this class formats (D-23); the product names are rows of the items.</summary>
    internal static ImmutableArray<string> CopyIds { get; } =
    [
        "camp.workshop.no-master", "camp.site.controlled", "camp.workshop.empty", "camp.workshop.ready-note",
        "camp.workshop.alarm", "camp.workshop.night", "camp.workshop.working", "camp.workshop.store-full",
        "camp.workshop.no-room", "camp.wait.danger", "camp.wait.route",
        "camp.workshop.no-wood", "camp.workshop.away", "camp.workshop.queue", "camp.workshop.queue.full",
        "camp.site.store", "camp.workshop.stash-wood", "camp.workshop.slot.percent",
        "camp.workshop.slot.empty", "camp.workshop.take", "camp.workshop.tile.wood", "camp.workshop.add",
        "camp.workshop.add.fact", "camp.workshop.queue-full",
        "camp.workshop.blocked.product", "camp.workshop.hint", "camp.workshop.label.ready",
        "camp.workshop.shelf.count", "camp.workshop.product", "camp.pending.craft", "camp.pending.uncraft",
        "camp.workshop.added", "camp.workshop.removed", "camp.workshop.moved", "camp.blocked.destroyed",
        "camp.access.site", "camp.error.unavailable",
    ];

    /// <summary>
    /// Builds the bench, or null for every other site, for a workshop that does not stand, and without its Works row or
    /// the facts. <paramref name="items"/> gets the fact lines of an item, the damage first.
    /// </summary>
    internal static CampBenchView? Build(CampOrderContext context, CampBuildingView? building,
            CampBuildingFacts? facts, ImmutableArray<CampOrderOffer>? rows, CampWindowOutcome? result, long now,
            Func<string, ImmutableArray<string>>? items)
    {
        return context.Site is { Kind: "Workshop", State: "Completed" } && building?.Works is { } works
                && facts is not null ? new Bench(context: context, building: building, works: works, facts: facts,
                        rows: rows, items: items).View(result: result, now: now) : null;
    }

    /// <summary>One bench as the host and the facts give it.</summary>
    private sealed class Bench
    {
        internal Bench(CampOrderContext context, CampBuildingView building, CampWorksRow works,
                CampBuildingFacts facts, ImmutableArray<CampOrderOffer>? rows,
                Func<string, ImmutableArray<string>>? items)
        {
            _context = context;
            _copy = context.Copy;
            _building = building;
            _works = works;
            _facts = facts;
            _rows = rows;
            _items = items;
            _full = works.Queue.Length >= facts.QueueLimit;
        }

        internal CampBenchView View(CampWindowOutcome? result, long now)
        {
            (string? feedback, string? feedbackId) = Feedback(result: result, now: now);
            return new CampBenchView
            {
                State = _copy.Text(id: State()),
                Queue = _copy.Format(id: _full ? "camp.workshop.queue.full" : "camp.workshop.queue",
                        arguments: [Whole(name: "count", value: _works.Queue.Length),
                            Whole(name: "limit", value: _facts.QueueLimit)]),
                Wood = _copy.Format(id: "camp.site.store", arguments: [
                    Whole(name: "count", value: _works.Wood ?? 0),
                    Whole(name: "limit", value: _works.WoodLimit ?? 0)]),
                StashWood = _works.StashWood is { } stash ? _copy.Format(id: "camp.workshop.stash-wood",
                        arguments: [Whole(name: "stock", value: stash)]) : null,
                Slots = [.. Enumerable.Range(start: 0, count: _facts.QueueLimit).Select(selector: Slot)],
                Products = [.. _facts.Recipes.Select(selector: Product)],
                Detail = _copy.Text(id: _full ? "camp.workshop.queue-full" : "camp.workshop.hint"),
                ReadyLabel = _copy.Text(id: "camp.workshop.label.ready"),
                Shelf = [.. _facts.Recipes.Select(selector: Cell)],
                Feedback = feedback,
                FeedbackId = feedbackId,
            };
        }

        private readonly CampOrderContext _context;
        private readonly FoundationCampCopy _copy;
        private readonly CampBuildingView _building;
        private readonly CampWorksRow _works;
        private readonly CampBuildingFacts _facts;
        private readonly ImmutableArray<CampOrderOffer>? _rows;
        private readonly Func<string, ImmutableArray<string>>? _items;
        private readonly bool _full;

        /// <summary>
        /// Gets the first line that is true, from what the player must change to what passes by itself. Finished
        /// products that the master has no room for are told also with an empty queue; no other wait is, because then
        /// there is nothing to make.
        /// </summary>
        private string State()
        {
            if (_works.Workers is 0)
            {
                return "camp.workshop.no-master";
            }

            if (CampWaitLines.Controlled(world: _context.World, kind: _context.Site.Kind))
            {
                return "camp.site.controlled";
            }

            string? stopped = CampWaitLines.Stopped(waiting: _works.Waiting,
                    room: "camp.workshop.no-room");
            if (_works.Queue.IsEmpty)
            {
                return _works.Products.IsEmpty ? "camp.workshop.empty"
                        : _works.Waiting is "Room" && stopped is not null ? stopped : "camp.workshop.ready-note";
            }

            if (_building.Alarm || _building.Night)
            {
                return _building.Alarm ? "camp.workshop.alarm" : "camp.workshop.night";
            }

            if (_works.Working is true)
            {
                return "camp.workshop.working";
            }

            return stopped ?? (StoreFull() ? "camp.workshop.store-full"
                    : WoodMissing() ? "camp.workshop.no-wood" : "camp.workshop.away");
        }

        /// <summary>
        /// Gets whether the wood is what the bench waits for: too little on it for the first product, none in the
        /// stash, and a master that stands at the bench with nothing to do. A master away from it may bring the last
        /// wood of the stash. While the stash has wood, the master fetches it.
        /// </summary>
        private bool WoodMissing()
        {
            return _facts.Recipe(product: _works.Queue[0]) is { } first && _works.Wood < first.Wood
                    && _works.StashWood is 0
                    && CampWaitLines.Holders(world: _context.World, job: role => Reader.Same(left: role.Site,
                            right: _context.Site.Kind)).Any(predicate: person => FoundationCampSites.Near(
                                    site: _context.Site, actor: Reader.Actor(world: _context.World,
                                            survivor: person.Id), ground: Reader.Ground(world: _context.World)));
        }

        /// <summary>
        /// Gets whether the shelf holds as many finished recipes as the level keeps. The host counts the products in
        /// items, so ten arrows are one recipe. The sum is a long: a count of the host never overflows it.
        /// </summary>
        private bool StoreFull()
        {
            long finished = _works.Products.Sum(selector: product =>
                    _facts.Recipe(product: product.DefinitionId) is { } recipe
                            ? ((long)product.Quantity + recipe.Quantity - 1) / recipe.Quantity : 0L);
            return _facts.Level(kind: _context.Site.Kind, tier: _context.Site.Tier)?.ProductStore is { } store
                    && finished >= store;
        }

        /// <summary>
        /// Gets one place of the queue. A press on a filled slot takes back the product that the slot shows. Entries
        /// beyond the limit, which a host can keep after a load, have no slot; the count tells their number.
        /// </summary>
        private CampBenchButton Slot(int position)
        {
            string name = QueueName + position.ToString(provider: CultureInfo.InvariantCulture);
            if (position >= _works.Queue.Length)
            {
                string free = _copy.Text(id: "camp.workshop.slot.empty");
                return new CampBenchButton { Name = name, Detail = free, Tooltip = free };
            }

            string product = _works.Queue[position];
            string? status = Status(kind: CampActionRows.UncraftKind, target: _context.Site.Id);
            string take = status is null ? OutOfReach() : Named(id: "camp.workshop.take", product: product);
            bool ready = status is "Accepted" && _context.InFlight is null;
            bool begun = position is 0 && (_works.Working is true || _works.Progress is > 0);
            return new CampBenchButton
            {
                Name = name,
                Product = product,
                Short = Letters(product: product),
                Caption = begun ? _copy.Format(id: "camp.workshop.slot.percent",
                        arguments: [Whole(name: "percent", value: _works.Progress ?? 0)]) : "",
                Detail = take,
                Tooltip = take,
                Enabled = ready,
                Terms = ready ? Terms(kind: CampActionRows.UncraftKind, place: position.ToString(
                        provider: CultureInfo.InvariantCulture), request: new
                        {
                            Site = _context.Site.Id,
                            Position = position,
                            Product = product,
                            Moves = _works.QueueMoves ?? 0,
                        }) : null,
            };
        }

        private CampBenchButton Product(CampBuildingRecipe recipe)
        {
            string? reason = Blocked(product: recipe.Product);
            bool ready = reason is null && _context.InFlight is null;
            string make = Make(recipe: recipe);
            return new CampBenchButton
            {
                Name = CraftName + recipe.Product,
                Product = recipe.Product,
                Title = Item(product: recipe.Product),
                Short = Letters(product: recipe.Product),
                Caption = _copy.Format(id: "camp.workshop.tile.wood",
                        arguments: [Whole(name: "wood", value: recipe.Wood)]),
                Detail = reason ?? make,
                Tooltip = reason is null ? make : make + "\n" + reason,
                Enabled = ready,
                Blocked = reason is not null,
                Terms = ready ? Terms(kind: CampActionRows.CraftKind, place: recipe.Product, request: new
                {
                    Site = _context.Site.Id,
                    Product = recipe.Product,
                }) : null,
            };
        }

        /// <summary>
        /// Gets why a product cannot be queued, or null when it can. The host sends the rows of the bench only to a
        /// player in reach, so a bench without them is too far away.
        /// </summary>
        private string? Blocked(string product)
        {
            if (Status(kind: CampActionRows.UncraftKind, target: _context.Site.Id) is null)
            {
                return OutOfReach();
            }

            return Status(kind: CampActionRows.CraftKind, target: product) switch
            {
                "Accepted" => null,
                "QueueFull" => _copy.Text(id: "camp.workshop.queue-full"),
                "NotEligible" => _copy.Text(id: "camp.workshop.blocked.product"),
                _ => _copy.Text(id: "camp.error.unavailable"),
            };
        }

        /// <summary>Gets the sentence of a product tile: the items, the wood and the damage of a weapon.</summary>
        private string Make(CampBuildingRecipe recipe)
        {
            string? fact = _items?.Invoke(arg: recipe.Product).FirstOrDefault();
            var arguments = new List<CampCopyArgument>
            {
                Whole(name: "count", value: recipe.Quantity),
                CampCopyArgument.Label(name: "name", value: Item(product: recipe.Product)),
                Whole(name: "wood", value: recipe.Wood),
            };
            if (fact is not null)
            {
                arguments.Add(item: CampCopyArgument.Label(name: "fact", value: fact));
            }

            return _copy.Format(id: fact is null ? "camp.workshop.add" : "camp.workshop.add.fact",
                    arguments: [.. arguments]);
        }

        /// <summary>Gets the cell of a product on the shelf, empty while none is finished.</summary>
        private CampBenchButton Cell(CampBuildingRecipe recipe)
        {
            string name = ReadyName + recipe.Product;
            int count = _works.Products.FirstOrDefault(predicate: product => Reader.Same(left: product.DefinitionId,
                    right: recipe.Product)).Quantity;
            if (count < 1)
            {
                return new CampBenchButton { Name = name, Detail = "", Tooltip = "" };
            }

            string ready = _copy.Format(id: "camp.workshop.product", arguments: [
                Whole(name: "count", value: count),
                CampCopyArgument.Label(name: "name", value: Item(product: recipe.Product))]);
            return new CampBenchButton
            {
                Name = name,
                Product = recipe.Product,
                Short = Letters(product: recipe.Product),
                Caption = _copy.Format(id: "camp.workshop.shelf.count",
                        arguments: [Whole(name: "count", value: count)]),
                Detail = ready,
                Tooltip = ready,
            };
        }

        /// <summary>
        /// Gets the answer to the last press at this bench: the pending label, a success for two seconds, or a refusal
        /// until the next press. The refusal of a full queue goes as soon as a place is free. Nothing here costs money,
        /// so no line speaks of money.
        /// </summary>
        private (string? Text, string? Id) Feedback(CampWindowOutcome? result, long now)
        {
            if (Own(submission: _context.InFlight))
            {
                string pending = Crafts(submission: _context.InFlight) ? "camp.pending.craft" : "camp.pending.uncraft";
                return (_copy.Text(id: pending), pending);
            }

            if (result is not { } outcome || !Own(submission: outcome.Submission)
                    || outcome.Accepted && now >= outcome.At + Interaction.NoticeMilliseconds
                    || outcome.Status is "QueueFull" && !_full)
            {
                return (null, null);
            }

            bool craft = Crafts(submission: outcome.Submission);
            if (outcome.Accepted)
            {
                string done = craft ? "camp.workshop.added" : "camp.workshop.removed";
                return (Named(id: done, product: Reader.Text(row: outcome.Submission.Terms.Request,
                        name: "Product")), done);
            }

            string reason = outcome.Status switch
            {
                "QueueFull" => "camp.workshop.queue-full",
                "Destroyed" => "camp.blocked.destroyed",
                "OutOfReach" => "camp.access.site",
                "NotEligible" => craft ? "camp.workshop.blocked.product" : "camp.workshop.moved",
                _ => "camp.error.unavailable",
            };
            return (outcome.Status is "OutOfReach" ? OutOfReach() : _copy.Text(id: reason), reason);
        }

        private string OutOfReach()
        {
            return _copy.Format(id: "camp.access.site", arguments: [CampCopyArgument.Label(name: "site",
                    value: CampRosterWording.SiteLabel(copy: _copy, world: _context.World,
                            siteId: _context.Site.Id))]);
        }

        /// <summary>Gets whether the request was a press at this bench; its subject starts with the site.</summary>
        private bool Own(CampWindowSubmission? submission)
        {
            return submission is not null
                    && submission.Terms.Kind is CampActionRows.CraftKind or CampActionRows.UncraftKind
                    && submission.Terms.Subject.StartsWith(value: _context.Site.Id + "|",
                            comparisonType: StringComparison.Ordinal);
        }

        private static bool Crafts(CampWindowSubmission? submission)
        {
            return submission?.Terms.Kind is CampActionRows.CraftKind;
        }

        /// <summary>
        /// Gets the terms of a press. The subject is the site and the place, never the bare site, so the order feedback
        /// of the site does not take the answer for its own.
        /// </summary>
        private CampWindowTerms Terms(string kind, string place, object request)
        {
            return new CampWindowTerms(kind: kind, request: JsonSerializer.SerializeToElement(value: request),
                    subject: _context.Site.Id + "|" + place, quantity: 1, price: 0);
        }

        private string? Status(string kind, string target)
        {
            return CampActionRows.Status(rows: _rows, kind: kind, target: target);
        }

        /// <summary>Formats a row that names a product with the items that one recipe gives.</summary>
        private string Named(string id, string product)
        {
            return _copy.Format(id: id, arguments: [
                Whole(name: "count", value: _facts.Recipe(product: product)?.Quantity ?? 1),
                CampCopyArgument.Label(name: "name", value: Item(product: product))]);
        }

        private string Item(string product)
        {
            return _copy.Text(id: "item." + product + ".name");
        }

        private string Letters(string product)
        {
            return new StringInfo(value: Item(product: product)).SubstringByTextElements(startingTextElement: 0,
                    lengthInTextElements: Math.Min(val1: 3, val2: new StringInfo(value: Item(product: product))
                            .LengthInTextElements));
        }

        private static CampCopyArgument Whole(string name, int value)
        {
            return CampCopyArgument.Integer(name: name, value: value);
        }
    }
}
