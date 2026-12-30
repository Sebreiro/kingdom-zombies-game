using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.IO;
using System.Linq;
using System.Text.Json;
using KingdomZombies.Core.Session;
using KingdomZombies.Core.Snapshot;
using KingdomZombies.Foundation.Camp;
using KingdomZombies.Foundation.Session;
using static KingdomZombies.Inspection.Camp.CampJson;
using Model = KingdomZombies.Foundation.Camp.FoundationCampInteraction;
using Roster = KingdomZombies.Foundation.Camp.FoundationCampRoster;

namespace KingdomZombies.Inspection.Camp;

/// <summary>
/// Makes the rows that the host sends for a camp of the inspection hub: the public world, the private camp scope of the
/// acting player and the status view with the carried money. The real People tab reads them as it reads a run. Every
/// row passes the checks of a guest and the readers of the client before anybody draws it, so a row that the game
/// would refuse stops the hub at once and names the sample.
/// <para>
/// The people list, the limits, the prices and the reasons come from the sample. A value that the People tab does not
/// show, such as the health of a building, is fixed.
/// </para>
/// </summary>
internal static class CampJobWire
{
    /// <summary>The control epoch of the acting player. Every view carries it.</summary>
    internal const long Epoch = 1;

    /// <summary>
    /// Makes the checked readback of a camp. A building sample gives the camp the numbers of its building, and the camp
    /// scope that the host sends to a player at that building.
    /// </summary>
    /// <param name="camp">The camp of the sample.</param>
    /// <param name="site">The building sample of the camp, or null for a People sample.</param>
    internal static FoundationRunReadback Readback(CampJobSample camp, CampSiteSample? site = null)
    {
        try
        {
            bool atMain = site is null or { Kind: CampJobSample.MainId };
            JsonElement world = site is null ? World(camp: camp) : CampSiteWire.World(sample: site,
                    world: World(camp: camp));
            ImmutableArray<JsonElement> orders = site is null ? [] : CampSiteWire.Rows(sample: site);
            var scope = new FoundationRunView(revision: 1, epoch: Epoch, token: 0, header: atMain
                    ? ScopeHeader(camp: camp) : CampSiteWire.AwayHeader(camp: camp), rows: atMain
                            ? [.. ScopeRows(camp: camp), .. orders] : orders);
            var status = new FoundationRunView(revision: 1, epoch: Epoch, token: 0, header: Status(camp: camp),
                    rows: []);
            var readback = new FoundationRunReadback(roster: Players(camp: camp), world: world,
                    views: ImmutableDictionary<string, FoundationRunView>.Empty.Add(key: Model.CampScope, value: scope)
                            .Add(key: "status", value: status), feedback: null);
            Check(camp: camp, world: world, readback: readback, atMain: atMain);
            return readback;
        }
        catch (Exception error) when (error is InvalidDataException or JsonException or KeyNotFoundException
                or InvalidOperationException)
        {
            throw CampJobSample.Fail(id: camp.Id, detail: error.Message);
        }
    }

    /// <summary>
    /// Gives the rows of one sample as one JSON text, so a test can feed the real model without the engine.
    /// </summary>
    /// <param name="document">The bytes of the camp document.</param>
    /// <param name="id">The ID of a People sample or of a building sample.</param>
    internal static string Wire(byte[] document, string id)
    {
        JsonElement data = ReadDocument(bytes: document, mapDependency: false);
        JsonElement definitions = data.GetProperty(propertyName: "definitions");
        JsonElement state = Find(rows: data.GetProperty(propertyName: "samples"), id: id);
        CampSiteSample? site = Same(left: Text(value: state, key: "surface"), right: CampSiteSample.Surface)
                ? CampSiteSample.Read(definitions: definitions, state: state) : null;
        CampJobSample camp = site?.Camp ?? CampJobSample.Read(definitions: definitions, state: state);
        FoundationRunReadback readback = Readback(camp: camp, site: site);
        FoundationRunView scope = readback.Views[Model.CampScope];
        return JsonSerializer.Serialize(value: new
        {
            Epoch,
            Survivor = camp.Player,
            readback.World,
            Camp = new { scope.Header, scope.Rows },
            Status = readback.Views["status"].Header,
        });
    }

    /// <summary>Makes one row of the camp scope.</summary>
    internal static JsonElement Offer(string kind, string? target, int? price, string status)
    {
        return JsonSerializer.SerializeToElement(value: new
        {
            Kind = kind,
            TargetId = target,
            Price = price,
            Status = status,
        });
    }

    private const string PlantPrefix = "plant.";

    /// <summary>
    /// The level of health that every living building of a People sample has. A building sample gives its own numbers.
    /// </summary>
    private const int Health = 100;

    /// <summary>The finished part and the whole of the work of a paid order.</summary>
    private const int WorkDone = 30;
    private const int WorkTotal = 90;

    /// <summary>The distance of a side building from the main building. The camp has one of each kind.</summary>
    private const int SideX = 10_000;

    /// <summary>
    /// Runs what a guest runs on the frames, then every reader of the tab that needs no text. The host sends the offers
    /// of the People tab only to a player at the main building, so their reader runs only for one.
    /// </summary>
    private static void Check(CampJobSample camp, JsonElement world, FoundationRunReadback readback, bool atMain)
    {
        foreach (string collection in new[] { "People", "Sites", "Works", "Plants" })
        {
            foreach (JsonElement row in world.GetProperty(propertyName: collection).EnumerateArray())
            {
                FoundationCampProtocol.ValidateRow(collection: collection, row: row);
            }
        }

        FoundationRunView scope = readback.Views[Model.CampScope];
        Require(condition: FoundationCampProtocol.ValidCampScope(frame: new FoundationRunFrame
        {
            Scope = Model.CampScope,
            Epoch = scope.Epoch,
            Token = scope.Token,
            Rows = scope.Rows,
        }, body: scope.Header), code: "WIRE_CAMP_SCOPE");
        Require(condition: CampRosterReader.People(world: world).Length == camp.People.Length, code: "People");
        Require(condition: CampRosterReader.Sites(world: world).Length == camp.Buildings.Length + 1, code: "Sites");
        Require(condition: CampRosterReader.Events(world: world).IsEmpty, code: "CampEvents");
        Require(condition: CampWorksReader.Read(world: world, items: null).Length == camp.Buildings.Length + 1,
                code: "Works");
        Require(condition: Model.Read(readback: readback, epoch: Epoch)?.AtMainBuilding == atMain, code: "Camp");
        if (atMain)
        {
            _ = CampRosterReader.ReadScope(readback: readback, epoch: Epoch, survivor: camp.Player);
        }
    }

    private static JsonElement World(CampJobSample camp)
    {
        return JsonSerializer.SerializeToElement(value: new
        {
            Clock = new
            {
                Day = 1,
                Night = Same(left: camp.Time, right: CampJobSample.Night),
                PhaseStartedAt = 0,
                PhaseEndsAt = (long?)null,
            },
            People = camp.People.OrderBy(keySelector: person => person.Id, comparer: StringComparer.Ordinal)
                    .Select(selector: PersonRow),
            Sites = camp.Buildings.Select(selector: building => SideSite(camp: camp, building: building)).Append(
                    element: MainSite(camp: camp)),
            Works = camp.Buildings.Select(selector: building => building.Job is null
                    ? HousingWorks(camp: camp, id: building.Id, places: building.Capacity, alarm: null)
                    : JobWorks(camp: camp, building: building)).Append(element: HousingWorks(camp: camp,
                            id: CampJobSample.MainId, places: camp.MainPlaces, alarm: camp.Alarm))
                    .OrderBy(keySelector: row => Text(value: row, key: "Id"), comparer: StringComparer.Ordinal),
            Plants = camp.People.Where(predicate: Gathers).Select(selector: person => person.Target)
                    .Distinct(comparer: StringComparer.Ordinal).Select(selector: food => new
                    {
                        Id = PlantPrefix + food,
                        Food = food,
                        X = -SideX,
                        Stock = 4,
                    }),
            CampEvents = Array.Empty<object>(),
        });
    }

    private static bool Gathers(CampJobPerson person)
    {
        return Same(left: person.Activity, right: "Gathering");
    }

    /// <summary>
    /// Makes one People row. The host gives a reason to three kinds of records only: danger to flight and defense,
    /// nightfall to the way home. A gatherer is at a plant, so the food of the sample becomes the plant of the world.
    /// </summary>
    private static JsonElement PersonRow(CampJobPerson person)
    {
        return JsonSerializer.SerializeToElement(value: new
        {
            person.Id,
            person.Ordinal,
            person.Role,
            person.Activity,
            TargetId = Gathers(person: person) ? PlantPrefix + person.Target : person.Target,
            Reason = person.Activity switch
            {
                "Fleeing" or "Defending" => "Danger",
                "Retreating" => "Nightfall",
                _ => null,
            },
            AtMainBuilding = person.Activity is "Idle" or "WaitingForEquipment" or "Depositing",
            ControllerSlot = person.Slot,
        });
    }

    private static JsonElement MainSite(CampJobSample camp)
    {
        bool ordered = camp.PendingTier > 0;
        int workers = At(camp: camp, activity: "Building", id: CampJobSample.MainId);
        return JsonSerializer.SerializeToElement(value: new
        {
            Id = CampJobSample.MainId,
            Kind = "Main",
            Side = "Center",
            X = 0,
            Tier = camp.MainTier,
            State = "Completed",
            Health,
            Maximum = Health,
            Order = ordered ? "Upgrade" : null,
            OrderTier = ordered ? camp.PendingTier : (int?)null,
            WorkDone = ordered ? WorkDone : (int?)null,
            WorkTotal = ordered ? WorkTotal : (int?)null,
            Workers = workers,
            Waiting = ordered ? OrderWait(camp: camp, workers: workers) : null,
        });
    }

    /// <summary>Gives the word for a paid order without a worker at it, or null while somebody works.</summary>
    private static string? OrderWait(CampJobSample camp, int workers)
    {
        return workers > 0 ? null : Same(left: camp.Time, right: CampJobSample.Night) ? "Night" : "Worker";
    }

    /// <summary>
    /// Makes the Sites row of a side building, also for a site where nothing was built and for a first building that is
    /// not finished.
    /// </summary>
    private static JsonElement SideSite(CampJobSample camp, CampJobBuilding building)
    {
        bool left = building.Id.StartsWith(value: "left.", comparisonType: StringComparison.Ordinal);
        bool ordered = building.Ordered;
        bool built = building.Tier > 0;
        int workers = At(camp: camp, activity: "Building", id: building.Id);
        return JsonSerializer.SerializeToElement(value: new
        {
            building.Id,
            Kind = char.ToUpperInvariant(c: building.Kind[0]) + building.Kind[1..],
            Side = left ? "Left" : "Right",
            X = left ? -SideX : SideX,
            building.Tier,
            State = ordered ? "Frame" : !built ? "Unbuilt" : building.Standing ? "Completed" : "Destroyed",
            Health = ordered || building.Standing ? Health : built ? 0 : (int?)null,
            Maximum = ordered || built ? Health : (int?)null,
            Order = ordered ? "Construction" : null,
            OrderTier = ordered ? 1 : (int?)null,
            WorkDone = ordered ? WorkDone : (int?)null,
            WorkTotal = ordered ? WorkTotal : (int?)null,
            Workers = workers,
            Waiting = ordered ? OrderWait(camp: camp, workers: workers) : null,
        });
    }

    /// <summary>Makes the Works row of a building that people sleep in. Only the main building has the bell.</summary>
    private static JsonElement HousingWorks(CampJobSample camp, string id, int places, bool? alarm)
    {
        return WorksRow(id: id, set: new Dictionary<string, object?>(comparer: StringComparer.Ordinal)
        {
            ["Inside"] = At(camp: camp, activity: "Sheltering", id: id),
            ["Places"] = places,
            ["Alarm"] = alarm,
        });
    }

    /// <summary>
    /// Makes the Works row of a building with a job. The lumberjacks are inside by day and carry the wood in the
    /// evening, so the sawmill works by day only. The master stands at the bench and is never inside. A building that
    /// waits has a full store.
    /// </summary>
    private static JsonElement JobWorks(CampJobSample camp, CampJobBuilding building)
    {
        bool bench = Same(left: building.Kind, right: "workshop");
        int busy = At(camp: camp, activity: bench ? "Crafting" : "Sawing", id: building.Id);
        int inside = Same(left: camp.Time, right: "day") ? busy : 0;
        int store = building.WoodStore;
        bool waits = building.Waiting is not null;
        var set = new Dictionary<string, object?>(comparer: StringComparer.Ordinal)
        {
            ["Workers"] = building.Job is { } job ? camp.Holders(job: job) : 0,
            ["WorkerLimit"] = building.Capacity,
            ["Working"] = !waits && (bench ? busy : inside) > 0,
            ["Wood"] = waits ? store : store / 2,
            ["WoodLimit"] = store,
            ["Waiting"] = building.Waiting,
        };
        if (bench)
        {
            set["Queue"] = busy > 0 ? new[] { "IT-26" } : [];
            set["QueueMoves"] = 0;
            set["Products"] = Array.Empty<object>();
            set["Progress"] = busy > 0 ? 50 : 0;
            set["StashWood"] = 0;
        }
        else
        {
            set["Inside"] = inside;
        }

        return WorksRow(id: building.Id, set: set);
    }

    /// <summary>
    /// Writes the fifteen members of a Works row in the order of the wire. A member that the kind of building does not
    /// use is null, as the reader of the client asks.
    /// </summary>
    private static JsonElement WorksRow(string id, Dictionary<string, object?> set)
    {
        return JsonSerializer.SerializeToElement(value: CampWorksProtocol.Fields.Select(selector: name =>
                KeyValuePair.Create(key: name, value: Same(left: name, right: "Id") ? id
                        : set.GetValueOrDefault(key: name))).ToDictionary(comparer: StringComparer.Ordinal));
    }

    private static int At(CampJobSample camp, string activity, string id)
    {
        return camp.People.Count(predicate: person => Same(left: person.Activity, right: activity)
                && Same(left: person.Target ?? "", right: id));
    }

    /// <summary>Makes the header of the camp scope for a player at the main building, with no food and no money there.
    /// </summary>
    private static JsonElement ScopeHeader(CampJobSample camp)
    {
        return JsonSerializer.SerializeToElement(value: new
        {
            AtMainBuilding = true,
            StashMoney = 0,
            Foods = FoundationCampQuote.Foods.Select(selector: food => new { DefinitionId = food.Food, Stock = 0 }),
            Tools = camp.Jobs.Where(predicate: job => job.stock is not null).Select(selector: job => new
            {
                Role = job.id,
                Stock = job.stock,
            }),
            Population = camp.People.Length,
            PopulationCap = camp.Places,
        });
    }

    /// <summary>
    /// Makes the rows of the camp scope in the order of the host: the recruit, every survivor by ID with every job,
    /// and the bell. The rows of the foods and of the building sites are left out: the People tab reads none of them.
    /// </summary>
    private static ImmutableArray<JsonElement> ScopeRows(CampJobSample camp)
    {
        string recruit = camp.People.Length >= camp.Places ? "PopulationLimit"
                : camp.Money < camp.RecruitPrice ? "InsufficientMoney" : "Accepted";
        return
        [
            Offer(kind: Roster.RecruitKind, target: null, price: camp.RecruitPrice, status: recruit),
            .. camp.People.OrderBy(keySelector: person => person.Id, comparer: StringComparer.Ordinal)
                    .SelectMany(selector: person => camp.Jobs.Select(selector: job => Offer(kind: Roster.RoleKind,
                            target: person.Id + "/" + job.id, price: job.price, status: JobStatus(camp: camp,
                                    person: person, job: job.id, price: job.price)))),
            Offer(kind: "camp-bell", target: CampJobSample.MainId, price: null,
                    status: camp.Alarm ? "AlarmActive" : "Accepted"),
        ];
    }

    /// <summary>Gives the status of a job change in the fixed order of the host. The money is the last check.</summary>
    private static string JobStatus(CampJobSample camp, CampJobPerson person, string job, int price)
    {
        if (person.Slot is not null)
        {
            return "Controlled";
        }

        if (Same(left: person.Role, right: job))
        {
            return "NotEligible";
        }

        return camp.Limit(job: job) is { } limit && camp.Holders(job: job) >= limit ? "JobFull"
                : camp.Money < price ? "InsufficientMoney" : "Accepted";
    }

    /// <summary>Makes the status header that the tab reads the carried money from. The rest is a healthy survivor.
    /// </summary>
    private static JsonElement Status(CampJobSample camp)
    {
        return JsonSerializer.SerializeToElement(value: new
        {
            SurvivorId = camp.Player,
            RootTime = 0,
            Health,
            Stamina = 100,
            MaximumHealth = Health,
            MaximumStamina = 100,
            Hud = new
            {
                Rest = "Resting",
                Load = "Normal",
                Weight = 0,
                Soft = 20,
                Severe = 40,
                Speed = 1,
                Cost = 1,
                camp.Money,
                Left = (object?)null,
                Right = (object?)null,
                LeftAttack = false,
                RightAttack = false,
                LeftShieldUp = false,
                RightShieldUp = false,
                Ammo = (int?)null,
                FlinchAt = (int?)null,
                AttackAt = (int?)null,
                AttackReady = (int?)null,
                LeftAt = (int?)null,
                LeftReady = (int?)null,
                RightAt = (int?)null,
                RightReady = (int?)null,
                HeavyHand = (string?)null,
                HeavyLands = (int?)null,
                ShoveAt = (int?)null,
                ShoveReady = (int?)null,
                StaggerUntil = (int?)null,
                DownAt = (int?)null,
                DownUntil = (int?)null,
                FoodAt = (int?)null,
                FoodReady = (int?)null,
                Food = Array.Empty<object>(),
                SprintBlock = "None",
            },
        });
    }

    /// <summary>Makes the roster of the session with the acting player as its host.</summary>
    private static FoundationSnapshot Players(CampJobSample camp)
    {
        return new FoundationSnapshot(sessionId: "hub", revision: 1, participants:
        [
            new FoundationParticipantState(bindingId: "local", label: "P1", slot: 1, ready: true,
                    actor: new FoundationActorState(sessionId: "hub", playerId: "player-1", actorId: camp.Player,
                            positionSubunits: 0, facing: 1, elapsedMilliseconds: 0)),
        ]);
    }
}
