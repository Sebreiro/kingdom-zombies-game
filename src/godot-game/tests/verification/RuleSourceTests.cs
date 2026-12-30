using System;
using System.Collections.Frozen;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using KingdomZombies.Core.Content;
using KingdomZombies.Foundation.Camp;
using KingdomZombies.Foundation.Camp.Cues;
using KingdomZombies.Foundation.Campaign;
using KingdomZombies.Foundation.Fight;
using KingdomZombies.Foundation.Inventory;
using KingdomZombies.Foundation.Session;
using Shouldly;
using Xunit;

namespace KingdomZombies.Verification.Tests;

/// <summary>What the screens read from the rule files: in an own run, in the run of a host and without a run.</summary>
public sealed class RuleSourceTests
{
    /// <summary>The club does 40 at the host and 18 on the own computer.</summary>
    [Fact]
    public void Guest_OtherCombatFile_ShowsTheHostDamage()
    {
        var rules = new RuleSource(packaged: Packaged);
        RuleCache<InventoryItemFacts> facts = Facts(rules: rules);
        Damage(facts: facts).ShouldBe(expected: "Damage 18");
        using var room = new RulesRoom(rules: RunDocuments.Embedded.With(path: Combat, bytes: Club(damage: 40)));

        room.Give(messages: [room.Baseline, .. room.Parts()]);
        rules.Use(documents: room.Guest.Rules.ShouldNotBeNull());
        Damage(facts: facts).ShouldBe(expected: "Damage 40");
        rules.Drop();
        Damage(facts: facts).ShouldBe(expected: "Damage 18");
    }

    /// <summary>
    /// The amount of blood follows from the damage in the files of the host: the blow of a club takes 40 there and 18
    /// on the own computer, and a heavy one half as much again.
    /// </summary>
    [Fact]
    public void Guest_OtherCombatFile_GivesTheBloodOfTheHost()
    {
        var rules = new RuleSource(packaged: Packaged);
        var harm = new RuleCache<FightHarm>(source: rules, build: () => FightHarm.Read(rules: rules));
        (double plain, double heavy) Blow()
        {
            FightHit hit = FightPlacesTests.Swing(item: "IT-04");
            EquipmentProjectionSubject bare = SoundStage.Person(id: "me");
            return (harm.Value.Of(hit: hit, victim: bare),
                    harm.Value.Of(hit: hit with { Heavy = true }, victim: bare));
        }

        Blow().ShouldBe(expected: (18, 27));
        using var room = new RulesRoom(rules: RunDocuments.Embedded.With(path: Combat, bytes: Club(damage: 40)));
        room.Give(messages: [room.Baseline, .. room.Parts()]);
        rules.Use(documents: room.Guest.Rules.ShouldNotBeNull());
        Blow().ShouldBe(expected: (40, 60));
        rules.Drop();
        Blow().ShouldBe(expected: (18, 27));
    }

    /// <summary>The own file counts only without a run, so a broken one does not stop a player who joins.</summary>
    [Fact]
    public void Guest_BrokenOwnFile_CanJoin()
    {
        var rules = new RuleSource(packaged: path => path is Combat ? [] : Packaged(path: path));
        RuleCache<InventoryItemFacts> facts = Facts(rules: rules);
        using var room = new RulesRoom(rules: RunDocuments.Embedded.With(path: Combat, bytes: Club(damage: 40)));

        room.Give(messages: [room.Baseline, .. room.Parts()]);
        room.Acks().ShouldBe(expected: 1);
        rules.Use(documents: room.Guest.Rules.ShouldNotBeNull());
        Damage(facts: facts).ShouldBe(expected: "Damage 40");
    }

    /// <summary>
    /// The same readers, which live as long as the game, show an own run with changed files, then the run of a host
    /// with other ones, and then the files of the game. The table names the damage of the club, the time of a stain, a
    /// name, the queue of the workshop and one stroke of the saw.
    /// </summary>
    [Fact]
    public void Rules_HostThenGuestThenNone_InOneProcess()
    {
        var rules = new RuleSource(packaged: Packaged);
        RuleCache<InventoryItemFacts> facts = Facts(rules: rules);
        var stain = new RuleCache<(double lifetime, double radius)>(source: rules, build: () => EffectLedger.Stain(
                zombies: JsonSerializer.Deserialize<JsonElement>(utf8Json: rules.Read(path: Zombies))));
        var buildings = new RuleCache<CampBuildingFacts>(source: rules, build: () => CampBuildingFacts.Parse(
                document: rules.Read(path: CampBuildingFacts.Path)));
        var saw = new RuleCache<(long stroke, long workshop)>(source: rules, build: () =>
                CampBuildingReader.Presentation(buildings: rules.Read(path: CampBuildingFacts.Path)
                        .ShouldNotBeNull()));
        var names = new RuleCache<FrozenDictionary<string, string>>(source: rules, build: () =>
                InventoryRules.Names(rules: rules));
        (string, double, string, int, long) Seen()
        {
            return (Damage(facts: facts), stain.Value.lifetime, names.Value[key: "IT-04"], buildings.Value.QueueLimit,
                    saw.Value.stroke);
        }

        (string, double, string, int, long) shipped = Seen();
        using var own = new RulesRoom(rules: Changed(damage: 25, factor: 2, name: "Own club"));
        rules.Use(documents: own.Host.Rules.ShouldNotBeNull());
        Seen().ShouldBe(expected: ("Damage 25", shipped.Item2 * 2, "Own club", shipped.Item4 * 2, shipped.Item5 * 2));
        using var other = new RulesRoom(rules: Changed(damage: 40, factor: 3, name: "Their club"));
        other.Give(messages: [other.Baseline, .. other.Parts()]);
        rules.Use(documents: other.Guest.Rules.ShouldNotBeNull());
        Seen().ShouldBe(expected: ("Damage 40", shipped.Item2 * 3, "Their club", shipped.Item4 * 3,
                shipped.Item5 * 3));
        rules.Drop();
        Seen().ShouldBe(expected: shipped);
    }

    /// <summary>A run asks in each frame. Nothing is read again before other files count.</summary>
    [Fact]
    public void Rules_SameDocumentsAgain_KeepTheVersion()
    {
        var rules = new RuleSource(packaged: Packaged);
        int built = 0;
        var cache = new RuleCache<int>(source: rules, build: () => ++built);
        rules.Drop();
        rules.Version.ShouldBe(expected: 0);
        rules.Use(documents: RunDocuments.Embedded);
        cache.Value.ShouldBe(expected: 1);
        rules.Use(documents: RunDocuments.Embedded);
        cache.Value.ShouldBe(expected: 1);
        rules.Version.ShouldBe(expected: 1);
        rules.Drop();
        cache.Value.ShouldBe(expected: 2);
    }

    /// <summary>Pictures, texts and the session file always come from the own game.</summary>
    [Theory]
    [InlineData("content/animation/fits-a.json")]
    [InlineData("content/config/presentation.json")]
    [InlineData("content/config/session-save.json")]
    [InlineData("content/packs/world.json")]
    public void Rules_FileOutsideTheSet_IsPackaged(string path)
    {
        byte[] own = [1, 2, 3];
        var rules = new RuleSource(packaged: asked => asked.Equals(value: path,
                comparisonType: StringComparison.Ordinal) ? own : null);
        rules.Read(path: path).ShouldBeSameAs(expected: own);
        rules.Read(path: Combat).ShouldBeNull();
        rules.Use(documents: RunDocuments.Embedded);
        rules.Read(path: path).ShouldBeSameAs(expected: own);
        rules.Read(path: Combat).ShouldBe(expected: Packaged(path: Combat));
        rules.Drop();
        rules.Read(path: path).ShouldBeSameAs(expected: own);
    }

    /// <summary>Gets the combat file of the game with another damage of the club.</summary>
    internal static byte[] Club(int damage)
    {
        JsonNode document = JsonNode.Parse(utf8Json: Packaged(path: Combat)).ShouldNotBeNull();
        JsonNode row = document[propertyName: "attacks"].ShouldNotBeNull().AsArray().Single(predicate: attack =>
                attack.ShouldNotBeNull()[propertyName: "itemRef"]?.GetValue<string>() is "IT-04").ShouldNotBeNull();
        row[propertyName: "damage"] = damage;
        return Encoding.UTF8.GetBytes(s: document.ToJsonString());
    }

    private const string Combat = "content/config/combat.json";
    private const string Items = "content/config/items.json";
    private const string Zombies = "content/config/zombies.json";

    /// <summary>
    /// Makes the files of a run with this damage and this name of the club. The time of a stain, the queue of the
    /// workshop and the stroke of the saw are as many times longer as the factor says.
    /// </summary>
    private static RunDocuments Changed(int damage, int factor, string name)
    {
        JsonNode items = Parsed(path: Items);
        items[propertyName: "definitions"].ShouldNotBeNull().AsArray().Single(predicate: item =>
                item.ShouldNotBeNull()[propertyName: "id"]?.GetValue<string>() is "IT-04")
                .ShouldNotBeNull()[propertyName: "name"] = name;
        JsonNode zombies = Parsed(path: Zombies);
        Multiply(parent: zombies[propertyName: "bloater"], name: "lifetimeSeconds", factor: factor);
        JsonNode buildings = Parsed(path: CampBuildingFacts.Path);
        Multiply(parent: buildings[propertyName: "workshop"], name: "queueLimit", factor: factor);
        Multiply(parent: buildings[propertyName: "presentation"], name: "sawCycleMilliseconds", factor: factor);
        return RunDocuments.Embedded.With(path: Combat, bytes: Club(damage: damage))
                .With(path: Items, bytes: Encoding.UTF8.GetBytes(s: items.ToJsonString()))
                .With(path: Zombies, bytes: Encoding.UTF8.GetBytes(s: zombies.ToJsonString()))
                .With(path: CampBuildingFacts.Path, bytes: Encoding.UTF8.GetBytes(s: buildings.ToJsonString()));
    }

    private static JsonNode Parsed(string path)
    {
        return JsonNode.Parse(utf8Json: Packaged(path: path)).ShouldNotBeNull();
    }

    private static void Multiply(JsonNode? parent, string name, int factor)
    {
        JsonObject row = parent.ShouldNotBeNull().AsObject();
        row[propertyName: name] = row[propertyName: name].ShouldNotBeNull().GetValue<int>() * factor;
    }

    private static byte[]? Packaged(string path)
    {
        return RunDocuments.Embedded.Bytes(path: path, limit: RunDocuments.MaximumDocumentBytes);
    }

    private static RuleCache<InventoryItemFacts> Facts(RuleSource rules)
    {
        return new RuleCache<InventoryItemFacts>(source: rules, build: () => InventoryRules.Facts(rules: rules));
    }

    private static string Damage(RuleCache<InventoryItemFacts> facts)
    {
        return facts.Value.Lines(definition: "IT-04")[index: 0];
    }
}
