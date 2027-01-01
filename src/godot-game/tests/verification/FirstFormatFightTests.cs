using System;
using System.Linq;
using System.Text.Json.Nodes;
using KingdomZombies.Core.Camp.Sites;
using KingdomZombies.Core.Campaign.Zombies;
using KingdomZombies.Core.Content;
using KingdomZombies.Core.Saves;
using KingdomZombies.Core.Session;
using KingdomZombies.Core.Snapshot;
using Shouldly;
using Xunit;

namespace KingdomZombies.Verification.Tests;

/// <summary>
/// Proves that a save of format 1 from the middle of a fight opens (D-06). The game itself wrote the tracked file on
/// day 3 of a LAN run, while a squad stood at a portal and the first zombie of its defence was out. So it has the rows
/// that <see cref="FirstFormatTests"/> lacks: zombies, a wave, a squad, dead, an arrow, works, guards and receipts.
/// </summary>
[Trait("Tier", "1")]
public sealed class FirstFormatFightTests
{
    /// <summary>The file has the bytes that the game wrote. Like the first save it is never written again.</summary>
    [Fact]
    public void FirstFight_File_IsUnchanged()
    {
        KeptSave.IsUnchanged(name: Name, sum: "6ba8c573d57b8432d6c6b996c02a7e258d6e36cd792f38cd5e4ed3ba0ec38f37");
    }

    /// <summary>The list shows the facts of the file, and its run part has the first inner version.</summary>
    [Fact]
    public void FirstFight_Check_HasItsHeader()
    {
        byte[] file = KeptSave.Bytes(name: Name);
        SaveHeader header = KeptSave.Header(file: file);
        (header.Format, header.Compatibility, header.Release).ShouldBe(expected: (1, 1, "0.1.0"));
        (header.RunId, header.RunName).ShouldBe(expected: ("6392cc54906a4634acc993c0fe6424a1", "Fight camp"));
        (header.Kind, header.Sequence, header.Day).ShouldBe(expected: (SaveKind.Manual, 17, 3));
        (header.Night, header.Victory).ShouldBe(expected: (false, false));
        (header.Elapsed, header.SavedAt).ShouldBe(expected: (1_937_214, 1_798_766_474));
        KeptSave.Version(file: file).ShouldBe(expected: 3);
    }

    /// <summary>
    /// The file has the pinned number of rows in each list that the first save lacks, and the pinned values of a few
    /// rows. The opened run has the same rows with the same values: the world, the people, the goods, the fight, the
    /// camp, the campaign and the receipts.
    /// </summary>
    [Fact]
    public void FirstFight_Read_OpensTheFight()
    {
        SavedRun saved = KeptSave.Read(file: KeptSave.Bytes(name: Name));
        saved.Settings.ShouldBe(expected: _settings);
        Rows(run: saved.Run).ShouldBe(expected: _rows);
        Values(run: saved.Run).ShouldBe(expected: _values);
        KeptSave.Links(saved: saved).ShouldBe(expected: _links);
        SavedRun opened = KeptSave.Pin(session: KeptSave.Open(saved: saved), settings: saved.Settings);
        Same(actual: opened, expected: saved);
        KeptSave.Links(saved: opened).ShouldBe(expected: _links);
    }

    /// <summary>
    /// The opened fight is saved in the present format and opened once more. It is still the same fight, and it goes
    /// on.
    /// </summary>
    [Fact]
    public void FirstFight_Write_ReadsAgain()
    {
        byte[] file = KeptSave.Bytes(name: Name);
        SavedRun saved = KeptSave.Read(file: file);
        SavedRun again = KeptSave.Written(header: KeptSave.Header(file: file), run: KeptSave.Pin(
                session: KeptSave.Open(saved: saved), settings: saved.Settings));
        again.Settings.ShouldBe(expected: _settings);
        Same(actual: again, expected: saved);
        KeptSave.Links(saved: again).ShouldBe(expected: _links);
        FoundationSession session = KeptSave.Open(saved: again);
        session.Step(elapsedMilliseconds: 5000);
        session.LocalWorld.elapsedMilliseconds.ShouldBe(expected: 1_942_214);
    }

    /// <summary>One changed byte in the body is found, so the other tests can fail.</summary>
    [Fact]
    public void FirstFight_Changed_IsRefused()
    {
        KeptSave.ChangedIsRefused(file: KeptSave.Bytes(name: Name));
    }

    private const string Name = "first-format-fight.kzsave";

    /// <summary>The shipped settings of the release 0.1.0. The host changed none of them.</summary>
    private static readonly RunSettings _settings = new()
    {
        StartNight = 2,
        DaySeconds = 600,
        NightSeconds = 300,
        StageDays = 3,
        NightWavePercent = 100,
        RetaliationPercent = 100,
    };

    /// <summary>
    /// The players of the two guests, each with its survivor. The first one was away at the time of the save, so only
    /// this list names its survivor.
    /// </summary>
    private static readonly string[] _links =
    [
        "78378018c72ebc644b5c8be7605775f2 survivor-05",
        "b9e7708ee455bbd838fb4c679e4681e7 survivor-02",
    ];

    /// <summary>The lists that are empty in the first save and not in this one, with their number of rows.</summary>
    private static readonly string[] _rows =
    [
        "Hostiles 1", "QuickReferences 1", "FatalHits 21", "Arrows 1", "Impacts 1", "Targets 27", "Deaths 21",
        "FoodReceipts 1", "AttackReceipts 1", "Cargo 12", "Intents 10", "JobChanges 1", "Harvests 1", "Slots 4",
        "Stores 1", "Benches 1", "Queue 2", "Products 4", "CampReceipts 1", "Waves 1", "Zombies 19", "Warriors 12",
        "Orders 1", "Members 5", "Contributors 3", "Weights 7",
    ];

    /// <summary>
    /// A few values of the file: the building in work, the living zombie, the living people, the goods and the finished
    /// buildings. The comparison of two runs cannot see what a conversion step lost, because both come after the step.
    /// </summary>
    private static readonly string[] _values =
    [
        "main Upgrade 3 paid 500 done 128.352 of 150 by survivor-03 survivor-04 survivor-06",
        "zombie-000019 health 65 Attack survivor-23", "People 24", "Items 353 with 836", "Buildings 10",
    ];

    /// <summary>The parts of a run that opening it leaves as they are.</summary>
    private static readonly string[] _parts =
    [
        "World", "Survivors", "Inventory", "Combat", "Loot", "Camp", "Campaign", "Succession", "FoodReceipts",
        "AttackReceipts", "CampReceipts",
    ];

    private static string[] Rows(RunSnapshotDocument run)
    {
        return
        [
            "Hostiles " + run.World.Hostiles.Length, "QuickReferences " + run.Inventory.QuickReferences.Length,
            "FatalHits " + run.Combat.FatalHits.Length, "Arrows " + run.Combat.Arrows.Length,
            "Impacts " + run.Combat.Impacts.Length, "Targets " + run.Loot.Targets.Length,
            "Deaths " + run.Loot.Deaths.Length, "FoodReceipts " + run.FoodReceipts.Length,
            "AttackReceipts " + run.AttackReceipts.Length,
            "Cargo " + run.Camp.People.Activities.Sum(selector: row => row.Cargo.Length),
            "Intents " + run.Camp.People.Intents.Length, "JobChanges " + run.Camp.People.JobChanges.Length,
            "Harvests " + run.Camp.Resources.Harvests.Length, "Slots " + run.Camp.Guards.Slots.Length,
            "Stores " + run.Camp.Works.Stores.Length, "Benches " + run.Camp.Works.Benches.Length,
            "Queue " + run.Camp.Works.Benches.Sum(selector: row => row.Queue.Length),
            "Products " + run.Camp.Works.Benches.Sum(selector: row => row.Products.Length),
            "CampReceipts " + run.CampReceipts.Length, "Waves " + run.Campaign.Waves.Length,
            "Zombies " + run.Campaign.Zombies.Length, "Warriors " + run.Campaign.Warriors.Length,
            "Orders " + run.Campaign.Orders.Length,
            "Members " + run.Campaign.Orders.Sum(selector: row => row.Members.Length),
            "Contributors " + run.Camp.Sites.Structures.Sum(selector: row => row.Order?.Contributors.Length ?? 0),
            "Weights " + run.Campaign.Waves.Sum(selector: row => row.Inputs.Weights.Length),
        ];
    }

    private static string[] Values(RunSnapshotDocument run)
    {
        CampStructureData[] sites = run.Camp.Sites.Structures;
        SnapshotSurvivorData[] living = [.. run.Population.Survivors.Where(predicate: row => row.Health > 0)];
        return
        [
            .. sites.Where(predicate: row => row.Order is not null).Select(selector: Work),
            .. living.Where(predicate: row => row.Hostile).Select(selector: row => Zombie(body: row,
                    zombie: run.Campaign.Zombies.Single(predicate: item => StringComparer.Ordinal.Equals(x: item.Id,
                            y: row.Id)))),
            "People " + living.Count(predicate: row => !row.Hostile),
            "Items " + run.Inventory.Items.Length + " with " + run.Inventory.Items.Sum(selector: row => row.Quantity),
            "Buildings " + sites.Count(predicate: row => row.CompletedTier > 0),
        ];
    }

    private static string Work(CampStructureData site)
    {
        SiteOrderData order = site.Order.ShouldNotBeNull();
        return FormattableString.Invariant(formattable: $"{site.Id} {order.Kind} {order.TargetTier} paid {order.Paid} ")
                + FormattableString.Invariant(formattable: $"done {order.WorkDone} of {order.WorkTotal} by ")
                + string.Join(separator: ' ', value: order.Contributors);
    }

    private static string Zombie(SnapshotSurvivorData body, ZombieRecord zombie)
    {
        return FormattableString.Invariant(formattable: $"{body.Id} health {body.Health} {zombie.Mode} ")
                + zombie.TargetId;
    }

    /// <summary>Compares each part of two runs by its text.</summary>
    private static void Same(SavedRun actual, SavedRun expected)
    {
        JsonNode found = Run(saved: actual);
        JsonNode wanted = Run(saved: expected);
        foreach (string part in _parts)
        {
            Text(node: found[part]).ShouldBe(expected: Text(node: wanted[part]), customMessage: part);
        }
    }

    /// <summary>Gives the run part of a save. Its survivors stand beside the other parts.</summary>
    private static JsonNode Run(SavedRun saved)
    {
        JsonNode run = JsonNode.Parse(utf8Json: saved.ToBody()).ShouldNotBeNull()["run"].ShouldNotBeNull();
        run["Survivors"] = run["Population"].ShouldNotBeNull()["Survivors"].ShouldNotBeNull().DeepClone();
        return run;
    }

    private static string Text(JsonNode? node)
    {
        return node.ShouldNotBeNull().ToJsonString();
    }
}
